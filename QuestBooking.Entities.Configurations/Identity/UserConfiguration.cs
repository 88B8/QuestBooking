using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Identity;

namespace QuestBooking.Entities.Configurations.Identity;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ConfigureAudit("users");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("users_role_check", "role IN (0, 1)");
        });
        builder.Property(x => x.FullName).IsRequired();
        builder.Property(x => x.Role).HasConversion<int>().HasDefaultValue(UserRole.Client);
        builder.HasIndex(x => x.Email, "users_email_key").IsUnique();
        builder.HasIndex(x => x.TelegramId, "users_telegram_id_key").IsUnique();
        builder.HasIndex(x => x.Login, "users_login_key").IsUnique();
    }
}
