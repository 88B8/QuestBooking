using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Bookings;
using QuestBooking.Repositories.Contracts.Models;
using QuestBooking.Repositories.Contracts.ReadRepositories;

namespace QuestBooking.Repositories.ReadRepositories;

internal sealed class BookingReadRepository(IReader reader) : IBookingReadRepository
{
    public Task<Booking?> FindAsync(Guid id, Guid? ownerId, CancellationToken ct) =>
        Bookings(ownerId).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<Booking>> ListAsync(BookingFilter filter, SeekKey? after, int take, CancellationToken ct)
    {
        var query = Bookings(filter.UserId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.SessionId is { } sessionId)
            query = query.Where(x => x.SessionId == sessionId);
        if (after is not null)
            query = query.Where(x => x.CreatedAt < after.At ||
                (x.CreatedAt == after.At && x.Id.CompareTo(after.Id) < 0));
        return query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Take(take).ToListAsync(ct);
    }

    private IQueryable<Booking> Bookings(Guid? ownerId)
    {
        var query = reader.Read<Booking>().Where(x => x.DeletedAt == null);
        return ownerId is { } id ? query.Where(x => x.UserId == id) : query;
    }
}
