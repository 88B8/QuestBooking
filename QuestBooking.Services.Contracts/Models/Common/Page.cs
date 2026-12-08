namespace QuestBooking.Services.Contracts.Models.Common;

public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);
