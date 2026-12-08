namespace QuestBooking.Api.Models.ResponseApiModels.Common;

public sealed record PageApiModel<T>(IReadOnlyList<T> Items, string? NextCursor);
