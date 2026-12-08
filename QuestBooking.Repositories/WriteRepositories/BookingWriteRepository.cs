using Microsoft.EntityFrameworkCore;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Bookings;
using QuestBooking.Entities.Scheduling;
using QuestBooking.Repositories.Contracts.WriteRepositories;

namespace QuestBooking.Repositories.WriteRepositories;

internal sealed class BookingWriteRepository(IReader reader, IWriter writer) : IBookingWriteRepository
{
    public Task<Booking?> FindForCreateAsync(Guid id, CancellationToken ct) =>
        reader.Read<Booking>().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Booking?> FindForTransitionAsync(Guid id, Guid? ownerId, CancellationToken ct)
    {
        var query = writer.Track<Booking>().Include(x => x.Session).Where(x => x.Id == id && x.DeletedAt == null);
        if (ownerId is { } userId)
            query = query.Where(x => x.UserId == userId);
        return query.SingleOrDefaultAsync(ct);
    }

    public Task<Session?> FindSessionAsync(Guid id, CancellationToken ct) =>
        reader.Read<Session>().Include(x => x.Quest).ThenInclude(x => x.Location)
            .Include(x => x.Quest).ThenInclude(x => x.Difficulty)
            .SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

    public void Add(Booking booking) => writer.Add(booking);
}
