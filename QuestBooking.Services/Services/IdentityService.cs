using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Contracts;
using QuestBooking.Entities.Identity;
using QuestBooking.Repositories.Contracts.ReadRepositories;
using QuestBooking.Repositories.Contracts.WriteRepositories;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Identity;
using QuestBooking.Services.Contracts.Services;
using QuestBooking.Services.Infrastructure;

namespace QuestBooking.Services.Services;

internal sealed class IdentityService(
    IUserReadRepository read, IUserWriteRepository write, IUnitOfWork work,
    IPasswordHasher<User> hasher, DummyCredential dummy) : IIdentityService
{
    public async Task<UserModel> RegisterAsync(RegisterModel input, CancellationToken ct)
    {
        var user = await CreateAsync(input, UserRole.Client, ct);
        return Map(user);
    }

    public async Task BootstrapAdminAsync(RegisterModel input, CancellationToken ct) =>
        _ = await CreateAsync(input, UserRole.Admin, ct);

    private async Task<User> CreateAsync(RegisterModel input, UserRole role, CancellationToken ct)
    {
        var login = Login(input.Login);
        var name = Validation.Text(input.FullName, 200);
        var email = Validation.Optional(input.Email, 254)?.ToLowerInvariant();
        var phone = Validation.Optional(input.Phone, 40);
        if (input.Password is null || input.Password.Length is < 12 or > 128 ||
            (email is not null && !new EmailAddressAttribute().IsValid(email)))
            throw Validation.Invalid();

        var credentials = new User { Login = login, FullName = name, Email = email, Phone = phone, Role = role };
        var hash = hasher.HashPassword(credentials, input.Password);
        var actor = AuditActor.System(role == UserRole.Admin ? "admin-bootstrap" : "registration");
        try
        {
            return await work.CommitAsync(async (_, token) =>
            {
                if (role == UserRole.Admin)
                {
                    var existing = await write.FindByLoginAsync(login, token);
                    if (existing is { DeletedAt: null, Role: UserRole.Admin })
                        return existing;
                    if (existing is not null)
                        throw new ScenarioException("login_conflict");
                    if (await write.HasActiveAdminAsync(token))
                        throw new ScenarioException("admin_exists");
                }

                var user = new User
                {
                    Login = login, FullName = name, Email = email, Phone = phone, Role = role, PasswordHash = hash
                };
                write.Add(user);
                return user;
            }, actor, ct);
        }
        catch (StorageConflictException error) when (error.Kind == StorageConflict.Unique)
        {
            if (error.Constraint == "users_email_key")
                throw new ScenarioException("email_conflict");
            if (error.Constraint == "users_login_key")
            {
                if (role == UserRole.Admin &&
                    await read.FindActiveByLoginAsync(login, ct) is { Role: UserRole.Admin } existing)
                    return existing;
                throw new ScenarioException("login_conflict");
            }
            throw;
        }
    }

    public async Task<UserModel> LoginAsync(LoginModel input, CancellationToken ct)
    {
        var login = Login(input.Login);
        if (input.Password is null || input.Password.Length is < 1 or > 128)
            throw Validation.Invalid();

        var user = await read.FindActiveByLoginAsync(login, ct);
        var result = hasher.VerifyHashedPassword(user ?? dummy.User, user?.PasswordHash ?? dummy.Hash, input.Password);
        if (user?.PasswordHash is null || result == PasswordVerificationResult.Failed)
            throw new ScenarioException("invalid_credentials");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var id = user.Id;
            var actor = user.Role == UserRole.Admin ? AuditActor.Admin(id) : AuditActor.Client(id);
            user = await work.CommitAsync(async (_, token) =>
            {
                var current = await write.FindActiveAsync(id, token);
                if (current?.PasswordHash is null)
                    throw new ScenarioException("invalid_credentials");

                var verification = hasher.VerifyHashedPassword(current, current.PasswordHash, input.Password);
                if (verification == PasswordVerificationResult.Failed)
                    throw new ScenarioException("invalid_credentials");
                if (verification == PasswordVerificationResult.SuccessRehashNeeded)
                    current.PasswordHash = hasher.HashPassword(current, input.Password);
                return current;
            }, actor, ct);
        }
        return Map(user);
    }

    public async Task<UserModel?> FindCurrentAsync(Guid id, CancellationToken ct) =>
        await read.FindActiveAsync(id, ct) is { } user ? Map(user) : null;

    private static UserModel Map(User user) => new(user.Id, user.FullName, user.Phone, user.Email,
        user.Login, user.Role == UserRole.Admin ? "admin" : "client");

    private static string Login(string? value)
    {
        var normalized = Validation.Text(value, 64).ToLowerInvariant();
        if (normalized.Length < 3 || normalized.Any(c =>
            c is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '_' or '-')))
            throw Validation.Invalid();
        return normalized;
    }
}

internal sealed class DummyCredential(IPasswordHasher<User> hasher)
{
    public User User { get; } = new();
    public string Hash { get; } = hasher.HashPassword(new User(), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
}
