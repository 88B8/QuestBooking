namespace QuestBooking.Api.Models.RequestApiModels.Identity;

public sealed record RegisterRequestApiModel(string Login, string Password, string FullName, string? Email = null, string? Phone = null);
