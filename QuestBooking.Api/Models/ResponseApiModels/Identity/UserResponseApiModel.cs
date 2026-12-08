namespace QuestBooking.Api.Models.ResponseApiModels.Identity;

public sealed record UserResponseApiModel(Guid Id, string FullName, string? Phone, string? Email, string? Login, string Role);
