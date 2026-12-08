using Microsoft.Extensions.DependencyInjection;
using QuestBooking.Repositories.Contracts.ReadRepositories;
using QuestBooking.Repositories.Contracts.WriteRepositories;
using QuestBooking.Repositories.ReadRepositories;
using QuestBooking.Repositories.WriteRepositories;

namespace QuestBooking.Repositories;

public static class RepositoryRegistration
{
    public static IServiceCollection AddQuestBookingRepositories(this IServiceCollection services) => services
        .AddScoped<ICatalogReadRepository, CatalogReadRepository>()
        .AddScoped<ICatalogWriteRepository, CatalogWriteRepository>()
        .AddScoped<IBookingReadRepository, BookingReadRepository>()
        .AddScoped<IBookingWriteRepository, BookingWriteRepository>()
        .AddScoped<IUserReadRepository, UserReadRepository>()
        .AddScoped<IUserWriteRepository, UserWriteRepository>();
}
