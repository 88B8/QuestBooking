namespace QuestBooking.Api.Models.RequestApiModels.Scheduling;

public sealed record CreateSessionRequestApiModel(Guid QuestId, DateTimeOffset StartsAt, string PriceKopecks, bool IsOpen = true);
