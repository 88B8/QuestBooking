namespace QuestBooking.Entities.Catalog;

public sealed class QuestGenre
{
    public Guid QuestId { get; set; }
    public Quest Quest { get; set; } = null!;
    public Guid GenreId { get; set; }
    public Genre Genre { get; set; } = null!;
}
