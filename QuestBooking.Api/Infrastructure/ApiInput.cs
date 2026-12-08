using System.Globalization;
using Microsoft.Extensions.Primitives;
using QuestBooking.Services.Contracts.Exceptions;

namespace QuestBooking.Api.Infrastructure;

internal static class ApiInput
{
    public static Guid Guid(string? input) => System.Guid.TryParseExact(input, "D", out var id) && id != System.Guid.Empty
        ? id : throw new ScenarioException("invalid_request");

    public static DateTimeOffset Timestamp(string? input)
    {
        if (input is null || input.Length is < 20 or > 27 || input[^1] != 'Z' ||
            !DateTimeOffset.TryParseExact(input,
                ["yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'"],
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value))
            throw new ScenarioException("invalid_request");
        if (input.Length > 20 && (input[19] != '.' || input.Length < 22))
            throw new ScenarioException("invalid_request");
        return value;
    }

    public static long Money(string? input)
    {
        if (string.IsNullOrEmpty(input) || (input.Length > 1 && input[0] == '0') ||
            input.Any(c => c is < '0' or > '9') ||
            !long.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            throw new ScenarioException("invalid_request");
        return value;
    }

    public static string Money(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Tag(Guid id, uint version) => $"\"{id:N}.{version:x8}\"";

    public static uint Version(Guid id, StringValues values)
    {
        if (values.Count == 0)
            throw new ScenarioException("if_match_required");
        if (values.Count != 1 || values[0] is not { Length: 43 } tag || tag[0] != '"' ||
            tag[^1] != '"' || tag[33] != '.' ||
            !System.Guid.TryParseExact(tag.AsSpan(1, 32), "N", out var tagId) ||
            !uint.TryParse(tag.AsSpan(34, 8), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var version))
            throw new ScenarioException("invalid_request");
        if (tagId != id || !string.Equals(tag, Tag(id, version), StringComparison.Ordinal))
            throw new ScenarioException("etag_mismatch");
        return version;
    }
}
