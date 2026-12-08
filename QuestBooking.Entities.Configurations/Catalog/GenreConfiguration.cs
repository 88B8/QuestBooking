using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Configurations.Catalog;

internal sealed class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ConfigureAudit("genres");
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.Name).IsRequired();
        builder.HasIndex(x => x.Name, "genres_name_key").IsUnique();
    }
}
