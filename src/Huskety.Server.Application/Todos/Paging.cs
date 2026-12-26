using System.Buffers.Text;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

/// <summary>Seiten mit opakem Cursor (Id des letzten Eintrags), Standard 100, hoechstens 500 je Abruf.</summary>
internal static class Paging
{
    public const int DefaultLimit = 100;
    public const int MaxLimit = 500;

    /// <summary>Prueft Cursor und Limit. Bei Fehler wird <paramref name="errors"/> gefuellt.</summary>
    public static (Guid? After, int Size) Read(string? cursor, int? limit, FieldErrors errors)
    {
        if (limit is < 1)
        {
            errors.Add("limit", "Must be at least 1.");
        }

        Guid? after = null;
        if (cursor is not null)
        {
            after = Decode(cursor);
            if (after is null)
            {
                errors.Add("cursor", "Is not valid.");
            }
        }

        return (after, Math.Min(limit ?? DefaultLimit, MaxLimit));
    }

    /// <summary>Schneidet die Seite zu. <paramref name="rows"/> enthaelt hoechstens einen Eintrag mehr als <paramref name="size"/>.</summary>
    public static Page<TDto> Cut<T, TDto>(IReadOnlyList<T> rows, int size, Func<T, TDto> map)
        where T : IOwnedRecord
    {
        var items = rows.Take(size).Select(map).ToList();
        var next = rows.Count > size ? Encode(rows[size - 1].Id) : null;
        return new Page<TDto>(items, next);
    }

    private static string Encode(Guid id) => Base64Url.EncodeToString(id.ToByteArray());

    private static Guid? Decode(string cursor)
    {
        var bytes = new byte[16];
        return Base64Url.IsValid(cursor) && Base64Url.TryDecodeFromChars(cursor, bytes, out var written) && written == bytes.Length
            ? new Guid(bytes)
            : null;
    }
}
