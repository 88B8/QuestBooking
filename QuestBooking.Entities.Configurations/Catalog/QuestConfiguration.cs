using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Configurations.Catalog;

internal sealed class QuestConfiguration : IEntityTypeConfiguration<Quest>
{
    public void Configure(EntityTypeBuilder<Quest> builder)
    {
        builder.ConfigureAudit("quests");
        builder.Property(x => x.Version).IsRowVersion();
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("quests_duration_minutes_check", "duration_minutes > 0");
            table.HasCheckConstraint("quests_min_players_check", "min_players > 0");
            table.HasCheckConstraint("quests_check", "max_players >= min_players");
            table.HasCheckConstraint("quests_min_age_check", "min_age >= 0");
        });
        builder.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("quests_location_id_fkey");
        builder.HasOne(x => x.Difficulty).WithMany().HasForeignKey(x => x.DifficultyId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("quests_difficulty_id_fkey");
        builder.Property(x => x.Title).IsRequired();
        builder.Property(x => x.MinAge).HasDefaultValue(0);
        builder.Property(x => x.HasActors).HasDefaultValue(false);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
    }
}
