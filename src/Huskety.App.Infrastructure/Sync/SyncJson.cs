using System.Globalization;
using System.Text.Json;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Wandelt Werte zwischen dem Domain-Modell und dem JSON-Wert einer Aenderung (Formate wie in der API: Datum, <c>HH:mm</c>, lokale Zeit).</summary>
internal static class SyncJson
{
    private const string _date = "yyyy-MM-dd";
    private const string _time = "HH:mm";
    private const string _moment = "yyyy-MM-dd'T'HH:mm";

    public static JsonElement Of(object? value) => JsonSerializer.SerializeToElement(value);

    public static JsonElement OfDate(DateOnly? value) => Of(FormatDate(value));

    public static JsonElement OfTime(TimeOnly? value) => Of(FormatTime(value));

    public static JsonElement OfMoment(DateTime? value) => Of(FormatMoment(value));

    public static string? FormatDate(DateOnly? value) => value?.ToString(_date, CultureInfo.InvariantCulture);

    public static string? FormatTime(TimeOnly? value) => value?.ToString(_time, CultureInfo.InvariantCulture);

    public static string? FormatMoment(DateTime? value) => value?.ToString(_moment, CultureInfo.InvariantCulture);

    public static JsonElement OfId(Guid? value) => Of(value?.ToString("D"));

    public static bool TryString(JsonElement json, out string value)
    {
        value = json.ValueKind == JsonValueKind.String ? json.GetString() ?? string.Empty : string.Empty;
        return json.ValueKind == JsonValueKind.String;
    }

    public static bool TryOptionalString(JsonElement json, out string? value)
    {
        value = json.ValueKind == JsonValueKind.String ? json.GetString() : null;
        return json.ValueKind is JsonValueKind.String or JsonValueKind.Null;
    }

    public static bool TryBool(JsonElement json, out bool value)
    {
        value = json.ValueKind == JsonValueKind.True;
        return json.ValueKind is JsonValueKind.True or JsonValueKind.False;
    }

    public static bool TryLong(JsonElement json, out long value)
    {
        value = 0;
        return json.ValueKind == JsonValueKind.Number && json.TryGetInt64(out value);
    }

    public static bool TryOptionalId(JsonElement json, out Guid? value)
    {
        value = null;
        if (json.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (json.ValueKind != JsonValueKind.String || !Guid.TryParse(json.GetString(), out var id))
        {
            return false;
        }

        value = id;
        return true;
    }

    public static bool TryDate(JsonElement json, out DateOnly? value) =>
        TryParsed(json, (string text, out DateOnly parsed) =>
            DateOnly.TryParseExact(text, _date, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed), out value);

    public static bool TryTime(JsonElement json, out TimeOnly? value) =>
        TryParsed(json, (string text, out TimeOnly parsed) =>
            TimeOnly.TryParseExact(text, _time, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed), out value);

    public static bool TryMoment(JsonElement json, out DateTime? value) =>
        TryParsed(json, (string text, out DateTime parsed) =>
            DateTime.TryParseExact(text, _moment, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed), out value);

    private delegate bool Parser<T>(string text, out T value);

    private static bool TryParsed<T>(JsonElement json, Parser<T> parse, out T? value)
        where T : struct
    {
        value = null;
        if (json.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (json.ValueKind != JsonValueKind.String || !parse(json.GetString() ?? string.Empty, out var parsed))
        {
            return false;
        }

        value = parsed;
        return true;
    }
}
