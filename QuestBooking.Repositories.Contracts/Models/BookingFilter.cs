using QuestBooking.Entities.Bookings;

namespace QuestBooking.Repositories.Contracts.Models;

public sealed record BookingFilter(Guid? UserId, BookingStatus? Status, Guid? SessionId);
