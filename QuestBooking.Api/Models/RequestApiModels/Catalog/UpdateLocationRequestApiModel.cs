namespace QuestBooking.Api.Models.RequestApiModels.Catalog;

public sealed record UpdateLocationRequestApiModel(string Name, string City, string Address, string? Metro, string? MapUrl, string? ContactPhone);
