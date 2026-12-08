namespace QuestBooking.Api.Models.ResponseApiModels.Bookings;

public sealed record BookingResponseApiModel(Guid Id, Guid SessionId, Guid UserId, int PlayerCount, string TotalPrice, string Status, DateTimeOffset? CompletedAt, DateTimeOffset CreatedAt);
