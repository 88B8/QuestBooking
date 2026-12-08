namespace QuestBooking.Services.Contracts.Models.Catalog;

public sealed record LocationInput(string Name, string City, string Address, string? Metro, string? MapUrl, string? ContactPhone);
