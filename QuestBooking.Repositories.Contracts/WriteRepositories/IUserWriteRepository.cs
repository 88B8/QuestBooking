using QuestBooking.Entities.Identity;

namespace QuestBooking.Repositories.Contracts.WriteRepositories;

public interface IUserWriteRepository
{
    Task<User?> FindByLoginAsync(string login, CancellationToken ct);
    Task<User?> FindActiveAsync(Guid id, CancellationToken ct);
    Task<bool> HasActiveAdminAsync(CancellationToken ct);
    void Add(User user);
}
