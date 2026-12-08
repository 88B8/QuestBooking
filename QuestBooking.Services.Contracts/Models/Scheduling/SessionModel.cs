namespace QuestBooking.Services.Contracts.Models.Scheduling;

public sealed record SessionModel(Guid Id, Guid QuestId, DateTimeOffset StartsAt, long PriceKopecks, bool IsOpen);
