namespace QuestBooking.Services.Contracts.Models.Common;

public sealed record Versioned<T>(Guid Id, uint Version, T Item);
