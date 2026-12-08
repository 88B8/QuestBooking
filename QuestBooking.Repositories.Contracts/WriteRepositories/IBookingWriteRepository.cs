using QuestBooking.Entities.Bookings;
using QuestBooking.Entities.Scheduling;

namespace QuestBooking.Repositories.Contracts.WriteRepositories;

public interface IBookingWriteRepository
{
    Task<Booking?> FindForCreateAsync(Guid id, CancellationToken ct);
    Task<Booking?> FindForTransitionAsync(Guid id, Guid? ownerId, CancellationToken ct);
    Task<Session?> FindSessionAsync(Guid id, CancellationToken ct);
    void Add(Booking booking);
}
