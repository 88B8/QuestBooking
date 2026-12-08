using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Context;
using QuestBooking.Repositories;
using QuestBooking.Services;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Identity;
using QuestBooking.Services.Contracts.Services;

var command = args.FirstOrDefault() is "migrate" or "bootstrap-admin" ? args[0] : null;
var builder = WebApplication.CreateBuilder(command is null ? args : args[1..]);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

var connection = Required(builder.Configuration, "ConnectionStrings:QuestBooking");
builder.Services.AddQuestBookingContext(connection);

if (command == "migrate")
{
    await using var migrator = builder.Build();
    var factory = migrator.Services.GetRequiredService<IDbContextFactory<QuestBookingDbContext>>();
    await using var context = await factory.CreateDbContextAsync();
    await context.Database.ExecuteSqlRawAsync("CREATE SCHEMA IF NOT EXISTS questbooking_meta");
    await context.Database.MigrateAsync();
    return;
}

builder.Services.AddQuestBookingRepositories();
var cursorKey = command == "bootstrap-admin"
    ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
    : Key(builder.Configuration, "Cursor:SigningKey");
builder.Services.AddQuestBookingServices(cursorKey);

if (command == "bootstrap-admin")
{
    await using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
    try
    {
        await identity.BootstrapAdminAsync(new RegisterModel(
            Required(builder.Configuration, "Bootstrap:Login"),
            Required(builder.Configuration, "Bootstrap:Password"),
            Required(builder.Configuration, "Bootstrap:FullName"), null, null), CancellationToken.None);
    }
    catch (ScenarioException exception)
    {
        Console.Error.WriteLine(exception.Code);
        Environment.ExitCode = 1;
    }
    return;
}

var issuer = Required(builder.Configuration, "Jwt:Issuer");
var audience = Required(builder.Configuration, "Jwt:Audience");
var jwtKey = Key(builder.Configuration, "Jwt:SigningKey");
if (jwtKey.AsSpan().SequenceEqual(cursorKey))
    throw new InvalidOperationException("JWT and cursor signing keys must differ.");
var securityKey = new SymmetricSecurityKey(jwtKey);
builder.Services.AddSingleton(provider =>
    new JwtTokens(issuer, audience, securityKey, provider.GetRequiredService<TimeProvider>()));

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ApiProblems.InvalidModel;
        options.SuppressMapClientErrors = true;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = false;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.JsonSerializerOptions.AllowDuplicateProperties = false;
        options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
        options.JsonSerializerOptions.RespectNullableAnnotations = true;
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.Converters.Add(new UuidConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcTimestampConverter());
    });

builder.Services.AddOpenApi(options => options.AddOperationTransformer((operation, context, _) =>
{
    if (context.Description.ActionDescriptor is ControllerActionDescriptor action)
        operation.OperationId = action.AttributeRouteInfo?.Name;
    return Task.CompletedTask;
}));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = issuer,
        ValidateAudience = true, ValidAudience = audience,
        ValidateIssuerSigningKey = true, IssuerSigningKey = securityKey,
        ValidateLifetime = true, RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero, ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        NameClaimType = "sub", RoleClaimType = ClaimTypes.Role
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            if (context.Principal?.Identity is not ClaimsIdentity identity ||
                !Guid.TryParseExact(context.Principal.FindFirstValue("sub"), "D", out var id) || id == Guid.Empty)
            {
                context.Fail("Invalid subject");
                return;
            }

            var service = context.HttpContext.RequestServices.GetRequiredService<IIdentityService>();
            var user = await service.FindCurrentAsync(id, context.HttpContext.RequestAborted);
            if (user is null)
            {
                context.Fail("Unknown subject");
                return;
            }

            foreach (var claim in identity.FindAll(ClaimTypes.Role).ToArray())
                identity.RemoveClaim(claim);
            identity.AddClaim(new Claim(ClaimTypes.Role, user.Role));
        },
        OnChallenge = async context =>
        {
            context.HandleResponse();
            await ApiProblems.WriteAsync(context.HttpContext, "unauthenticated");
        },
        OnForbidden = context => ApiProblems.WriteAsync(context.HttpContext, "forbidden")
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Client", policy => policy.RequireAuthenticatedUser().RequireRole("client"));
    options.AddPolicy("Admin", policy => policy.RequireAuthenticatedUser().RequireRole("admin"));
});

var rateLimit = builder.Configuration.GetValue("AuthRateLimit:PermitLimit", 30);
var rateWindow = builder.Configuration.GetValue("AuthRateLimit:WindowSeconds", 60);
if (rateLimit < 1 || rateWindow < 1)
    throw new InvalidOperationException("Auth rate limiting settings must be positive.");

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth-ip", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rateLimit, Window = TimeSpan.FromSeconds(rateWindow), QueueLimit = 0
        }));
    options.OnRejected = async (rejected, _) =>
    {
        var seconds = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry)
            ? (int)Math.Ceiling(retry.TotalSeconds)
            : rateWindow;
        rejected.HttpContext.Response.Headers.RetryAfter = Math.Max(1, seconds)
            .ToString(System.Globalization.CultureInfo.InvariantCulture);
        await ApiProblems.WriteAsync(rejected.HttpContext, "rate_limit_exceeded");
    };
});
builder.Services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"]);

var app = builder.Build();
app.Use(async (context, next) =>
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
        return;
    }
    catch (Exception exception) when (!context.Response.HasStarted)
    {
        var code = ApiProblems.ExceptionCode(exception);
        if (code == "internal_error")
            app.Logger.LogError("Unhandled {ExceptionType} during {OperationId} at {StackTrace}",
                exception.GetType().Name, context.TraceIdentifier, exception.StackTrace);
        context.Response.Clear();
        if (context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null ||
            context.Request.Path.StartsWithSegments("/api/v1/auth"))
            context.Response.Headers.CacheControl = "no-store";
        await ApiProblems.WriteAsync(context, code);
    }
    finally
    {
        if (context.GetEndpoint() is RouteEndpoint route)
        {
            app.Logger.LogInformation("HTTP {Method} {Route} {Status} {DurationMs} {OperationId} {Code}",
                context.Request.Method, route.RoutePattern.RawText, context.Response.StatusCode,
                timer.ElapsedMilliseconds, context.TraceIdentifier, context.Items[typeof(ApiProblems)]);
        }
    }
});

app.UseStatusCodePages(context => ApiProblems.WriteAsync(context.HttpContext,
    ApiProblems.StatusCode(context.HttpContext.Response.StatusCode), context.HttpContext.Response.StatusCode));
app.UseRouting();
app.Use(async (context, next) =>
{
    if (context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null ||
        context.Request.Path.StartsWithSegments("/api/v1/auth"))
        context.Response.Headers.CacheControl = "no-store";

    await next(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = entry => entry.Tags.Contains("ready") });
if (app.Environment.IsDevelopment())
    app.MapOpenApi();
await app.RunAsync();

static string Required(IConfiguration configuration, string name) =>
    configuration[name] is { Length: > 0 } value && !string.IsNullOrWhiteSpace(value)
        ? value : throw new InvalidOperationException($"Missing configuration: {name}");

static byte[] Key(IConfiguration configuration, string name)
{
    var key = Encoding.UTF8.GetBytes(Required(configuration, name));
    if (key.Length < 32)
        throw new InvalidOperationException($"Signing key is shorter than 32 bytes: {name}");
    return key;
}
