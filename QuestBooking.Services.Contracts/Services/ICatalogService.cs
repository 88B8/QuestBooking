using QuestBooking.Services.Contracts.Models.Catalog;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Models.Scheduling;

namespace QuestBooking.Services.Contracts.Services;

public interface ICatalogService
{
    Task<Page<T>> ListAsync<T>(PageRequest page, Caller? admin, CancellationToken ct) where T : class;
    Task<Versioned<T>> GetAsync<T>(Guid id, bool admin, CancellationToken ct) where T : class;
    Task<Page<QuestModel>> ListQuestsAsync(QuestQuery query, PageRequest page, CancellationToken ct);
    Task<Page<SessionModel>> ListAvailableSessionsAsync(Guid questId, DateTimeOffset from, DateTimeOffset to,
        PageRequest page, CancellationToken ct);
    Task<Versioned<T>> CreateAsync<T>(object input, Caller admin, CancellationToken ct) where T : class;
    Task<Versioned<T>> UpdateAsync<T>(Guid id, uint version, object input, Caller admin, CancellationToken ct)
        where T : class;
    Task ArchiveAsync<T>(Guid id, uint version, Caller admin, CancellationToken ct) where T : class;
}
