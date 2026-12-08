using QuestBooking.Entities.Identity;
using QuestBooking.Entities.Scheduling;

namespace QuestBooking.Entities.Bookings;

public sealed class Booking : AuditedEntity
{
    public Guid SessionId { get; set; }
    public Session Session { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int PlayerCount { get; set; }
    public long TotalPrice { get; set; }
    public BookingStatus Status { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
