using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Scheduling;

public sealed class Session : CatalogEntity
{
    public Guid QuestId { get; set; }
    public Quest Quest { get; set; } = null!;
    public DateTimeOffset StartsAt { get; set; }
    public long PriceKopecks { get; set; }
    public bool IsOpen { get; set; } = true;
}
