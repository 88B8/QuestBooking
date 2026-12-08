using QuestBooking.Entities.Bookings;
using QuestBooking.Repositories.Contracts.Models;

namespace QuestBooking.Repositories.Contracts.ReadRepositories;

public interface IBookingReadRepository
{
    Task<Booking?> FindAsync(Guid id, Guid? ownerId, CancellationToken ct);
    Task<List<Booking>> ListAsync(BookingFilter filter, SeekKey? after, int take, CancellationToken ct);
}
