using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using QuestBooking.Entities.Identity;
using QuestBooking.Services.Contracts.Services;
using QuestBooking.Services.Infrastructure;
using QuestBooking.Services.Services;

namespace QuestBooking.Services;

public static class ServiceRegistration
{
    public static IServiceCollection AddQuestBookingServices(this IServiceCollection services, byte[] cursorKey) =>
        services.AddSingleton(new CursorCodec(cursorKey))
            .AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>()
            .AddSingleton<DummyCredential>()
            .AddScoped<IIdentityService, IdentityService>()
            .AddScoped<ICatalogService, CatalogService>()
            .AddScoped<IBookingService, BookingService>();
}
