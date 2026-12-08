using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Bookings;
using QuestBooking.Entities.Catalog;
using QuestBooking.Entities.Scheduling;
using QuestBooking.Repositories.Contracts.Models;
using QuestBooking.Repositories.Contracts.ReadRepositories;

namespace QuestBooking.Repositories.ReadRepositories;

internal sealed class CatalogReadRepository(IReader reader) : ICatalogReadRepository
{
    public Task<List<T>> ListAsync<T>(bool admin, SeekKey? after, int take, CancellationToken ct)
        where T : CatalogEntity
    {
        if (typeof(T) == typeof(Session))
            return ListSessionsAsync<T>(after, take, ct);

        var query = Catalog<T>(admin);
        if (after is not null)
            query = query.Where(item => item.Id.CompareTo(after.Id) > 0);
        return query.OrderBy(item => item.Id).Take(take).ToListAsync(ct);
    }

    private async Task<List<T>> ListSessionsAsync<T>(SeekKey? after, int take, CancellationToken ct)
    {
        var items = await PageSessions(reader.Read<Session>().Where(x => x.DeletedAt == null), after, take)
            .ToListAsync(ct);
        return items.Cast<T>().ToList();
    }

    public Task<T?> FindAsync<T>(Guid id, bool admin, CancellationToken ct) where T : CatalogEntity =>
        Catalog<T>(admin).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<Quest>> ListQuestsAsync(QuestFilter filter, SeekKey? after, int take, CancellationToken ct)
    {
        var query = Quests(false);
        if (filter.City is { } city)
        {
            var pattern = city.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            query = query.Where(x => EF.Functions.ILike(x.Location.City, pattern, "\\"));
        }
        if (filter.DifficultyId is { } difficultyId)
            query = query.Where(x => x.DifficultyId == difficultyId);
        if (filter.GenreId is { } genreId)
            query = query.Where(x => x.Genres.Any(g => g.GenreId == genreId && g.Genre.DeletedAt == null));
        if (after is not null)
            query = query.Where(x => x.Id.CompareTo(after.Id) > 0);
        return query.OrderBy(x => x.Id).Take(take).ToListAsync(ct);
    }

    public Task<List<Session>> ListAvailableSessionsAsync(Guid questId, DateTimeOffset from, DateTimeOffset to,
        DateTimeOffset now, SeekKey? after, int take, CancellationToken ct)
    {
        var occupied = reader.Read<Booking>().Where(x => x.DeletedAt == null && x.Status != BookingStatus.Cancelled);
        var query = reader.Read<Session>().Where(x => x.QuestId == questId && x.DeletedAt == null && x.IsOpen
            && x.Quest.DeletedAt == null && x.Quest.IsActive
            && x.Quest.Location.DeletedAt == null && x.Quest.Difficulty.DeletedAt == null
            && x.StartsAt >= from && x.StartsAt < to && x.StartsAt > now
            && !occupied.Any(b => b.SessionId == x.Id));
        return PageSessions(query, after, take).ToListAsync(ct);
    }

    private IQueryable<T> Catalog<T>(bool admin) where T : CatalogEntity =>
        typeof(T) == typeof(Quest) ? (IQueryable<T>)Quests(admin) : reader.Read<T>().Where(x => x.DeletedAt == null);

    private IQueryable<Quest> Quests(bool admin)
    {
        var query = reader.Read<Quest>().Where(x => x.DeletedAt == null);
        if (!admin)
            query = query.Where(x => x.IsActive && x.Location.DeletedAt == null && x.Difficulty.DeletedAt == null);
        return query.Include(x => x.Genres.Where(g => g.Genre.DeletedAt == null));
    }

    private static IQueryable<Session> PageSessions(IQueryable<Session> query, SeekKey? after, int take)
    {
        if (after is not null)
            query = query.Where(x => x.StartsAt > after.At ||
                (x.StartsAt == after.At && x.Id.CompareTo(after.Id) > 0));
        return query.OrderBy(x => x.StartsAt).ThenBy(x => x.Id).Take(take);
    }
}
