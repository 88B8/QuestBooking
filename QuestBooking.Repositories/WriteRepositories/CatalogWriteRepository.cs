using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Bookings;
using QuestBooking.Entities.Catalog;
using QuestBooking.Entities.Scheduling;
using QuestBooking.Repositories.Contracts.WriteRepositories;

namespace QuestBooking.Repositories.WriteRepositories;

internal sealed class CatalogWriteRepository(IWriter writer) : ICatalogWriteRepository
{
    public Task<T?> FindAsync<T>(Guid id, CancellationToken ct) where T : CatalogEntity
    {
        var query = typeof(T) == typeof(Quest)
            ? (IQueryable<T>)writer.Track<Quest>().Include(x => x.Genres)
            : writer.Track<T>();
        return query.SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);
    }

    public Task<bool> ExistsAsync<T>(Guid id, CancellationToken ct) where T : CatalogEntity =>
        writer.Track<T>().AnyAsync(x => x.Id == id && x.DeletedAt == null, ct);

    public Task<int> CountGenresAsync(Guid[] ids, CancellationToken ct) =>
        writer.Track<Genre>().CountAsync(x => ids.Contains(x.Id) && x.DeletedAt == null, ct);

    public Task<bool> InUseAsync(CatalogEntity entity, CancellationToken ct) => entity switch
    {
        Location => writer.Track<Quest>().AnyAsync(x => x.LocationId == entity.Id && x.DeletedAt == null, ct),
        Difficulty => writer.Track<Quest>().AnyAsync(x => x.DifficultyId == entity.Id && x.DeletedAt == null, ct),
        Genre => writer.Track<QuestGenre>().AnyAsync(x => x.GenreId == entity.Id && x.Quest.DeletedAt == null, ct),
        Quest => writer.Track<Session>().AnyAsync(x => x.QuestId == entity.Id && x.DeletedAt == null, ct),
        Session => writer.Track<Booking>().AnyAsync(x => x.SessionId == entity.Id && x.DeletedAt == null
            && (x.Status == BookingStatus.Pending || x.Status == BookingStatus.Confirmed), ct),
        _ => throw new ArgumentOutOfRangeException(nameof(entity))
    };

    public void Add<T>(T entity) where T : CatalogEntity => writer.Add(entity);

    public bool ReplaceGenres(Quest quest, Guid[] genreIds)
    {
        var previous = quest.Genres.Select(x => x.GenreId).ToHashSet();
        if (previous.SetEquals(genreIds))
            return false;

        var updated = genreIds.ToHashSet();
        foreach (var link in quest.Genres.Where(x => !updated.Contains(x.GenreId)).ToArray())
        {
            quest.Genres.Remove(link);
            writer.Remove(link);
        }
        foreach (var id in updated.Except(previous))
            quest.Genres.Add(new QuestGenre { GenreId = id });
        writer.Touch(quest);
        return true;
    }
}
