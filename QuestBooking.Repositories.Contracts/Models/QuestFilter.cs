namespace QuestBooking.Repositories.Contracts.Models;

public sealed record QuestFilter(string? City, Guid? DifficultyId, Guid? GenreId);
