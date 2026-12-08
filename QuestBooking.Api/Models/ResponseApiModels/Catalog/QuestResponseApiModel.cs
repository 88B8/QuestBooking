namespace QuestBooking.Api.Models.ResponseApiModels.Catalog;

public sealed record QuestResponseApiModel(Guid Id, Guid LocationId, Guid DifficultyId, string Title, string? Description, int DurationMinutes, int MinPlayers, int MaxPlayers, int MinAge, bool HasActors, bool IsActive, Guid[] GenreIds);
