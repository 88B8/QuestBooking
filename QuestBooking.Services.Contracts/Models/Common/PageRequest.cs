namespace QuestBooking.Services.Contracts.Models.Common;

public sealed record PageRequest(int Limit, string? Cursor);
