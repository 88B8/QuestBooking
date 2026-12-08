using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Configurations.Catalog;

internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ConfigureAudit("locations");
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.City).IsRequired();
        builder.Property(x => x.Address).IsRequired();
    }
}
