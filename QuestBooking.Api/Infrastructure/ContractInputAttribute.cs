using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;
using QuestBooking.Services.Contracts.Exceptions;

namespace QuestBooking.Api.Infrastructure;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ContractInputAttribute(params string[] allowedQuery) : Attribute, IAsyncResourceFilter
{
    public bool EmptyBody { get; set; }
    public bool JsonBody { get; set; }

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        foreach (var (name, values) in request.Query)
        {
            if (!allowedQuery.Contains(name, StringComparer.Ordinal) || values.Count != 1 ||
                string.IsNullOrEmpty(values[0]))
                throw new ScenarioException("invalid_request");

            var value = values[0]!;
            if (name.EndsWith("Id", StringComparison.Ordinal))
                _ = ApiInput.Guid(value);
            if (name == "limit" && !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                throw new ScenarioException("invalid_request");
        }

        if (context.RouteData.Values.TryGetValue("id", out var id))
            _ = ApiInput.Guid(id?.ToString());

        if (EmptyBody)
        {
            var bytes = new byte[1];
            if (await request.Body.ReadAsync(bytes.AsMemory(), context.HttpContext.RequestAborted) != 0)
                throw new ScenarioException("invalid_request");
        }

        if (JsonBody)
        {
            var contentType = request.ContentType?.Split(';', 2)[0].Trim();
            if (!string.Equals(contentType, "application/json", StringComparison.OrdinalIgnoreCase))
                throw new ScenarioException("unsupported_media_type");
        }

        await next();
    }
}
