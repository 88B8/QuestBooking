namespace QuestBooking.Entities.Catalog;

public sealed class Quest : CatalogEntity
{
    public Guid LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public Guid DifficultyId { get; set; }
    public Difficulty Difficulty { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public int MinPlayers { get; set; }
    public int MaxPlayers { get; set; }
    public int MinAge { get; set; }
    public bool HasActors { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<QuestGenre> Genres { get; set; } = new List<QuestGenre>();
}
