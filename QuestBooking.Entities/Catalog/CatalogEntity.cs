namespace QuestBooking.Entities.Catalog;

public abstract class CatalogEntity : AuditedEntity
{
    public uint Version { get; set; }
}
