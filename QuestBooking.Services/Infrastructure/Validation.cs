using QuestBooking.Services.Contracts.Exceptions;

namespace QuestBooking.Services.Infrastructure;

internal static class Validation
{
    public static string Text(string? value, int max)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > max)
            throw Invalid();
        return trimmed;
    }

    public static string? Optional(string? value, int max) => value is null ? null : Text(value, max);

    public static void Id(Guid id)
    {
        if (id == Guid.Empty)
            throw Invalid();
    }

    public static ScenarioException Invalid() => new("invalid_request");
}
