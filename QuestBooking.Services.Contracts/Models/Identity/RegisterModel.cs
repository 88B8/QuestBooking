namespace QuestBooking.Services.Contracts.Models.Identity;

public sealed record RegisterModel(string Login, string Password, string FullName, string? Email, string? Phone);
