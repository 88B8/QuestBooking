using QuestBooking.Entities.Catalog;
using QuestBooking.Entities.Scheduling;
using QuestBooking.Repositories.Contracts.Models;

namespace QuestBooking.Repositories.Contracts.ReadRepositories;

public interface ICatalogReadRepository
{
    Task<List<T>> ListAsync<T>(bool admin, SeekKey? after, int take, CancellationToken ct) where T : CatalogEntity;
    Task<T?> FindAsync<T>(Guid id, bool admin, CancellationToken ct) where T : CatalogEntity;
    Task<List<Quest>> ListQuestsAsync(QuestFilter filter, SeekKey? after, int take, CancellationToken ct);
    Task<List<Session>> ListAvailableSessionsAsync(Guid questId, DateTimeOffset from, DateTimeOffset to,
        DateTimeOffset now, SeekKey? after, int take, CancellationToken ct);
}
