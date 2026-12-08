using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Bookings;

namespace QuestBooking.Entities.Configurations.Bookings;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ConfigureAudit("bookings");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("bookings_player_count_check", "player_count > 0");
            table.HasCheckConstraint("bookings_total_price_check", "total_price >= 0");
            table.HasCheckConstraint("bookings_status_check", "status IN (0, 1, 2, 3)");
        });
        builder.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("bookings_session_id_fkey");
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("bookings_user_id_fkey");
        builder.Property(x => x.Status).HasConversion<int>().HasDefaultValue(BookingStatus.Pending);
        builder.HasIndex(x => x.SessionId, "one_booking_per_session")
            .IsUnique().HasFilter("status <> 2 AND deleted_at IS NULL");
    }
}
