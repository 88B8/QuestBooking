namespace QuestBooking.Api.Models.RequestApiModels.Catalog;

public sealed record UpdateQuestRequestApiModel(Guid LocationId, Guid DifficultyId, string Title, int DurationMinutes, int MinPlayers, int MaxPlayers, Guid[] GenreIds, string? Description, int MinAge, bool HasActors, bool IsActive);
