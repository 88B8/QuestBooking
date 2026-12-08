using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using QuestBooking.Entities.Configurations;

namespace QuestBooking.Context;

public sealed class QuestBookingDbContext(DbContextOptions<QuestBookingDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyQuestBookingConfigurations();
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(property.Name == "Version"
                    ? "xmin"
                    : JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
            }
        }
    }
}
