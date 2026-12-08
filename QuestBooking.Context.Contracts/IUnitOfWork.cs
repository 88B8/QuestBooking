using QuestBooking.Entities.Contracts;

namespace QuestBooking.Context.Contracts;

public interface IUnitOfWork
{
    Task<T> CommitAsync<T>(
        Func<DateTimeOffset, CancellationToken, Task<T>> operation, AuditActor actor, CancellationToken cancellationToken);
}
