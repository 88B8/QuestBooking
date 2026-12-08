namespace QuestBooking.Api.Models.RequestApiModels.Bookings;

public sealed record CreateBookingRequestApiModel(Guid Id, Guid SessionId, int PlayerCount);
