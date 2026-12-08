namespace QuestBooking.Services.Contracts.Models.Catalog;

public sealed record LocationModel(Guid Id, string Name, string City, string Address, string? Metro, string? MapUrl, string? ContactPhone);
