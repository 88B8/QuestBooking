using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using QuestBooking.Repositories.Contracts.Models;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Models;

namespace QuestBooking.Services.Infrastructure;

internal sealed class CursorCodec(byte[] secret)
{
    public SeekKey? Read(PageRequest page, string scope, bool timed = false)
    {
        if (page.Limit is < 1 or > 100)
            throw Validation.Invalid();
        if (page.Cursor is null)
            return null;

        try
        {
            if (page.Cursor.Length > 4096)
                throw Invalid();
            var parts = page.Cursor.Split('.');
            if (parts.Length != 2)
                throw Invalid();
            var payload = WebEncoders.Base64UrlDecode(parts[0]);
            var mac = WebEncoders.Base64UrlDecode(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(mac, HMACSHA256.HashData(secret, payload)))
                throw Invalid();
            var cursor = JsonSerializer.Deserialize<CursorPayload>(payload);
            if (cursor is null || cursor.Scope != scope || cursor.Id == Guid.Empty || cursor.At.HasValue != timed)
                throw Invalid();
            return new SeekKey(cursor.Id, cursor.At);
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            throw Invalid();
        }
    }

    public Page<T> Page<TEntity, T>(List<TEntity> rows, int limit, string scope,
        Func<TEntity, T> map, Func<TEntity, SeekKey> getKey)
    {
        var items = rows.Take(limit).Select(map).ToArray();
        if (rows.Count <= limit)
            return new Page<T>(items, null);

        var key = getKey(rows[limit - 1]);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new CursorPayload(scope, key.Id, key.At));
        var cursor = WebEncoders.Base64UrlEncode(payload) + "." +
            WebEncoders.Base64UrlEncode(HMACSHA256.HashData(secret, payload));
        return new Page<T>(items, cursor);
    }

    public static string Scope(params object?[] values) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(values))));

    private static ScenarioException Invalid() => new("invalid_cursor");
}
