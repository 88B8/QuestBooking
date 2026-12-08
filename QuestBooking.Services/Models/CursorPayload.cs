namespace QuestBooking.Services.Models;

internal sealed record CursorPayload(string Scope, Guid Id, DateTimeOffset? At);
