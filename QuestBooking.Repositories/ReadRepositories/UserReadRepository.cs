using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Identity;
using QuestBooking.Repositories.Contracts.ReadRepositories;

namespace QuestBooking.Repositories.ReadRepositories;

internal sealed class UserReadRepository(IReader reader) : IUserReadRepository
{
    public Task<User?> FindActiveAsync(Guid id, CancellationToken ct) =>
        reader.Read<User>().SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

    public Task<User?> FindActiveByLoginAsync(string login, CancellationToken ct) =>
        reader.Read<User>().SingleOrDefaultAsync(x => x.Login == login && x.DeletedAt == null, ct);
}
