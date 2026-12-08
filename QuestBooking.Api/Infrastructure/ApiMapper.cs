using QuestBooking.Api.Models.ResponseApiModels.Bookings;
using QuestBooking.Api.Models.ResponseApiModels.Catalog;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Api.Models.ResponseApiModels.Identity;
using QuestBooking.Api.Models.ResponseApiModels.Scheduling;
using QuestBooking.Services.Contracts.Models.Bookings;
using QuestBooking.Services.Contracts.Models.Catalog;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Models.Identity;
using QuestBooking.Services.Contracts.Models.Scheduling;

namespace QuestBooking.Api.Infrastructure;

internal static class ApiMapper
{
    public static PageApiModel<TApi> MapPage<TModel, TApi>(Page<TModel> page, Func<TModel, TApi> map) =>
        new(page.Items.Select(map).ToArray(), page.NextCursor);

    public static UserResponseApiModel Map(UserModel x) => new(x.Id, x.FullName, x.Phone, x.Email, x.Login, x.Role);
    public static LocationResponseApiModel Map(LocationModel x) =>
        new(x.Id, x.Name, x.City, x.Address, x.Metro, x.MapUrl, x.ContactPhone);
    public static DifficultyResponseApiModel Map(DifficultyModel x) => new(x.Id, x.Name);
    public static GenreResponseApiModel Map(GenreModel x) => new(x.Id, x.Name);
    public static QuestResponseApiModel Map(QuestModel x) =>
        new(x.Id, x.LocationId, x.DifficultyId, x.Title, x.Description, x.DurationMinutes, x.MinPlayers,
            x.MaxPlayers, x.MinAge, x.HasActors, x.IsActive, x.GenreIds);
    public static SessionResponseApiModel Map(SessionModel x) =>
        new(x.Id, x.QuestId, x.StartsAt, ApiInput.Money(x.PriceKopecks), x.IsOpen);
    public static BookingResponseApiModel Map(BookingModel x) =>
        new(x.Id, x.SessionId, x.UserId, x.PlayerCount, ApiInput.Money(x.TotalPrice), x.Status, x.CompletedAt, x.CreatedAt);
}
