using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities;

namespace QuestBooking.Entities.Configurations;

public static class PersistenceMapping
{
    public static void ApplyQuestBookingConfigurations(this ModelBuilder builder) =>
        builder.ApplyConfigurationsFromAssembly(typeof(PersistenceMapping).Assembly);

    internal static void ConfigureAudit<T>(this EntityTypeBuilder<T> builder, string table)
        where T : AuditedEntity
    {
        builder.ToTable(table, "public");
        builder.HasKey(x => x.Id).HasName(table + "_pkey");
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
