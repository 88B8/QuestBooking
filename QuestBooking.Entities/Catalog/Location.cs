namespace QuestBooking.Entities.Catalog;

public sealed class Location : CatalogEntity
{
    public string Name { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string? Metro { get; set; }
    public string? MapUrl { get; set; }
    public string? ContactPhone { get; set; }
}
