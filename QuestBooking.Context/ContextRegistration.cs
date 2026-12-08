using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuestBooking.Constants.Database;
using QuestBooking.Context.Contracts;

namespace QuestBooking.Context;

public static class ContextRegistration
{
    public static IServiceCollection AddQuestBookingContext(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContextFactory<QuestBookingDbContext>(options => Configure(options, connectionString));
        services.AddScoped<PersistenceSession>();
        services.AddScoped<IReader>(services => services.GetRequiredService<PersistenceSession>());
        services.AddScoped<IWriter>(services => services.GetRequiredService<PersistenceSession>());
        services.AddScoped<IUnitOfWork>(services => services.GetRequiredService<PersistenceSession>());
        return services;
    }

    internal static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Persistence.HistorySchema));
}
