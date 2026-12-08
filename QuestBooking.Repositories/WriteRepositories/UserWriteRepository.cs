using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Identity;
using QuestBooking.Repositories.Contracts.WriteRepositories;

namespace QuestBooking.Repositories.WriteRepositories;

internal sealed class UserWriteRepository(IWriter writer) : IUserWriteRepository
{
    public Task<User?> FindByLoginAsync(string login, CancellationToken ct) =>
        writer.Track<User>().SingleOrDefaultAsync(x => x.Login == login, ct);

    public Task<User?> FindActiveAsync(Guid id, CancellationToken ct) =>
        writer.Track<User>().SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

    public Task<bool> HasActiveAdminAsync(CancellationToken ct) =>
        writer.Track<User>().AnyAsync(x => x.DeletedAt == null && x.Role == UserRole.Admin, ct);

    public void Add(User user) => writer.Add(user);
}
