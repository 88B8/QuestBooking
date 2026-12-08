using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Scheduling;

namespace QuestBooking.Entities.Configurations.Scheduling;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ConfigureAudit("sessions");
        builder.Property(x => x.Version).IsRowVersion();
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("sessions_price_kopecks_check", "price_kopecks >= 0");
        });
        builder.HasOne(x => x.Quest).WithMany().HasForeignKey(x => x.QuestId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("sessions_quest_id_fkey");
        builder.Property(x => x.IsOpen).HasDefaultValue(true);
        builder.HasIndex(x => new { x.QuestId, x.StartsAt }, "sessions_active_start")
            .IsUnique().HasFilter("deleted_at IS NULL");
    }
}
