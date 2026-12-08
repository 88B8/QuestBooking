using QuestBooking.Entities.Identity;

namespace QuestBooking.Repositories.Contracts.ReadRepositories;

public interface IUserReadRepository
{
    Task<User?> FindActiveAsync(Guid id, CancellationToken ct);
    Task<User?> FindActiveByLoginAsync(string login, CancellationToken ct);
}
