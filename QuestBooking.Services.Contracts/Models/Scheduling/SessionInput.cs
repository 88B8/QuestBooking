namespace QuestBooking.Services.Contracts.Models.Scheduling;

public sealed record SessionInput(Guid QuestId, DateTimeOffset StartsAt, long PriceKopecks, bool IsOpen);
