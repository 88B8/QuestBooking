namespace QuestBooking.Services.Contracts.Models.Bookings;

public sealed record CreateBookingModel(Guid Id, Guid SessionId, int PlayerCount);
