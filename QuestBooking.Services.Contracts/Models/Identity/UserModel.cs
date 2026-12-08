namespace QuestBooking.Services.Contracts.Models.Identity;

public sealed record UserModel(Guid Id, string FullName, string? Phone, string? Email, string? Login, string Role);
