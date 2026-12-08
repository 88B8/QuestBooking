using QuestBooking.Services.Contracts.Models.Identity;

namespace QuestBooking.Services.Contracts.Services;

public interface IIdentityService
{
    Task<UserModel> RegisterAsync(RegisterModel input, CancellationToken ct);
    Task<UserModel> LoginAsync(LoginModel input, CancellationToken ct);
    Task<UserModel?> FindCurrentAsync(Guid id, CancellationToken ct);
    Task BootstrapAdminAsync(RegisterModel input, CancellationToken ct);
}
