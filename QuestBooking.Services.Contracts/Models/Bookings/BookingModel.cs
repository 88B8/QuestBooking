namespace QuestBooking.Services.Contracts.Models.Bookings;

public sealed record BookingModel(Guid Id, Guid SessionId, Guid UserId, int PlayerCount, long TotalPrice, string Status, DateTimeOffset? CompletedAt, DateTimeOffset CreatedAt);
