namespace QuestBooking.Services.Contracts.Models.Catalog;

public sealed record QuestQuery(string? City, Guid? DifficultyId, Guid? GenreId);
