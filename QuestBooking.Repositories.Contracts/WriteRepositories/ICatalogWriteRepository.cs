using QuestBooking.Entities.Catalog;

namespace QuestBooking.Repositories.Contracts.WriteRepositories;

public interface ICatalogWriteRepository
{
    Task<T?> FindAsync<T>(Guid id, CancellationToken ct) where T : CatalogEntity;
    Task<bool> ExistsAsync<T>(Guid id, CancellationToken ct) where T : CatalogEntity;
    Task<int> CountGenresAsync(Guid[] ids, CancellationToken ct);
    Task<bool> InUseAsync(CatalogEntity entity, CancellationToken ct);
    void Add<T>(T entity) where T : CatalogEntity;
    bool ReplaceGenres(Quest quest, Guid[] genreIds);
}
