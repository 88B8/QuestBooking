namespace QuestBooking.Api.Models.ResponseApiModels.Identity;

public sealed record TokenResponseApiModel(string AccessToken, string TokenType, int ExpiresIn);
