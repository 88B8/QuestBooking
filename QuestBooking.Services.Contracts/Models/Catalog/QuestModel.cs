namespace QuestBooking.Services.Contracts.Models.Catalog;

public sealed record QuestModel(Guid Id, Guid LocationId, Guid DifficultyId, string Title, string? Description, int DurationMinutes, int MinPlayers, int MaxPlayers, int MinAge, bool HasActors, bool IsActive, Guid[] GenreIds);
