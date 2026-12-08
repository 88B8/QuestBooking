namespace QuestBooking.Api.Models.RequestApiModels.Catalog;

public sealed record CreateQuestRequestApiModel(Guid LocationId, Guid DifficultyId, string Title, int DurationMinutes, int MinPlayers, int MaxPlayers, Guid[] GenreIds, string? Description = null, int MinAge = 0, bool HasActors = false, bool IsActive = true);
