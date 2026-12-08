namespace QuestBooking.Api.Models.ResponseApiModels.Catalog;

public sealed record LocationResponseApiModel(Guid Id, string Name, string City, string Address, string? Metro, string? MapUrl, string? ContactPhone);
