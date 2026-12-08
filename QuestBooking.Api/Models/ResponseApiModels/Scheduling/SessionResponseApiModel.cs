namespace QuestBooking.Api.Models.ResponseApiModels.Scheduling;

public sealed record SessionResponseApiModel(Guid Id, Guid QuestId, DateTimeOffset StartsAt, string PriceKopecks, bool IsOpen);
