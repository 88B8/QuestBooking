using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Configurations.Catalog;

internal sealed class DifficultyConfiguration : IEntityTypeConfiguration<Difficulty>
{
    public void Configure(EntityTypeBuilder<Difficulty> builder)
    {
        builder.ConfigureAudit("difficulties");
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.Name).IsRequired();
        builder.HasIndex(x => x.Name, "difficulties_name_key").IsUnique();
    }
}
