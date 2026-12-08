using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuestBooking.Constants.Database;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Contracts;

namespace QuestBooking.Context;

internal sealed class PersistenceSession(
    IDbContextFactory<QuestBookingDbContext> factory,
    TimeProvider clock) : IReader, IWriter, IUnitOfWork, IAsyncDisposable
{
    private QuestBookingDbContext? _context;
    private QuestBookingDbContext Context => _context ??= factory.CreateDbContext();

    public IQueryable<T> Read<T>() where T : class => Context.Set<T>().AsNoTracking();
    public IQueryable<T> Track<T>() where T : class => Context.Set<T>();

    public void Add<T>(T entity) where T : class => Context.Add(entity);
    public void Remove<T>(T entity) where T : class => Context.Remove(entity);

    public void Touch<T>(T entity) where T : class =>
        Context.Entry(entity).Property(nameof(IAuditedEntity.UpdatedAt)).IsModified = true;

    public async Task<T> CommitAsync<T>(
        Func<DateTimeOffset, CancellationToken, Task<T>> operation, AuditActor actor, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await Context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);
                var now = clock.GetUtcNow();
                var result = await operation(now, cancellationToken);
                ApplyAudit(actor, now);
                await Context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception exception)
            {
                await DisposeAsync();
                var postgres = FindCause<PostgresException>(exception);
                switch (postgres?.SqlState)
                {
                    case PostgresErrorCodes.SerializationFailure:
                        if (attempt < Persistence.TransactionAttempts)
                        {
                            await Task.Delay(TimeSpan.FromMilliseconds(20 * attempt), cancellationToken);
                            continue;
                        }
                        throw new StorageConflictException(StorageConflict.Serialization);
                    case PostgresErrorCodes.UniqueViolation:
                        throw new StorageConflictException(StorageConflict.Unique, postgres.ConstraintName);
                    case PostgresErrorCodes.ForeignKeyViolation:
                        throw new StorageConflictException(StorageConflict.ForeignKey, postgres.ConstraintName);
                }

                if (exception is DbUpdateConcurrencyException)
                    throw new StorageConflictException(StorageConflict.Concurrency);
                if (FindCause<NpgsqlException>(exception) is { IsTransient: true })
                    throw new StorageConflictException(StorageConflict.Unavailable);
                throw;
            }
        }
    }

    private static T? FindCause<T>(Exception exception) where T : Exception
    {
        for (Exception? cause = exception; cause is not null; cause = cause.InnerException)
            if (cause is T match)
                return match;
        return null;
    }

    private void ApplyAudit(AuditActor actor, DateTimeOffset now)
    {
        foreach (var entry in Context.ChangeTracker.Entries<IAuditedEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedBy = actor.Value;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = actor.Value;
                    if (entry.Property(x => x.DeletedAt).IsModified && entry.Entity.DeletedAt is not null)
                        entry.Entity.DeletedBy = actor.Value;
                    break;
                case EntityState.Deleted:
                    throw new InvalidOperationException("Audited entities must be archived.");
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        var context = _context;
        _context = null;
        if (context is not null)
            await context.DisposeAsync();
    }
}
