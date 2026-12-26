using System.Text.Json;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>
/// Der JSON-Wert einer Aenderung. Die <c>Try*</c>-Methoden pruefen Typ und Grenzwerte wie die REST-API
/// (<see cref="Fields"/>) und liefern false bei einem ungueltigen Wert.
/// </summary>
internal readonly record struct SyncValue(JsonElement Json)
{
    private bool IsNull => Json.ValueKind == JsonValueKind.Null;

    public bool TryRequiredText(int max, out string text)
    {
        text = string.Empty;
        if (Json.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var errors = new FieldErrors();
        text = Fields.Required(Json.GetString(), "value", max, errors) ?? string.Empty;
        return !errors.Any;
    }

    public bool TryOptionalText(int max, bool trim, out string? text)
    {
        text = null;
        if (IsNull)
        {
            return true;
        }

        if (Json.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var errors = new FieldErrors();
        var raw = trim ? Json.GetString()?.Trim() : Json.GetString();
        text = Fields.Optional(raw, "value", max, errors);
        return !errors.Any;
    }

    public bool TryFlag(out bool flag)
    {
        flag = Json.ValueKind == JsonValueKind.True;
        return Json.ValueKind is JsonValueKind.True or JsonValueKind.False;
    }

    public bool TryNumber(out long number)
    {
        number = 0;
        return Json.ValueKind == JsonValueKind.Number && Json.TryGetInt64(out number);
    }

    public bool TryId(out Guid? id)
    {
        id = null;
        if (IsNull)
        {
            return true;
        }

        if (Json.ValueKind == JsonValueKind.String && Guid.TryParse(Json.GetString(), out var parsed))
        {
            id = parsed;
            return true;
        }

        return false;
    }

    public bool TryDate(out DateOnly? date) => TryParsed(Fields.Date, out date);

    public bool TryTime(out TimeOnly? time) => TryParsed(Fields.Time, out time);

    public bool TryReminder(out DateTime? at) => TryParsed(Fields.Reminder, out at);

    private bool TryParsed<T>(Func<string?, string, FieldErrors, T?> parse, out T? value)
        where T : struct
    {
        value = null;
        if (IsNull)
        {
            return true;
        }

        if (Json.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var errors = new FieldErrors();
        value = parse(Json.GetString(), "value", errors);
        return !errors.Any;
    }
}
