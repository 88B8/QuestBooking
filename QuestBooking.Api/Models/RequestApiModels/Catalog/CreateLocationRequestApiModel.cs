namespace QuestBooking.Api.Models.RequestApiModels.Catalog;

public sealed record CreateLocationRequestApiModel(string Name, string City, string Address, string? Metro = null, string? MapUrl = null, string? ContactPhone = null);
