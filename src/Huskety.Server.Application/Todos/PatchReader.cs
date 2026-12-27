using System.Text.Json;

namespace Huskety.Server.Application.Todos;

/// <summary>Liest einen JSON Merge Patch: fehlend heisst "nicht aendern", <c>null</c> heisst "leeren". Unbekannte Felder sind Fehler.</summary>
internal sealed class PatchReader
{
    private readonly Dictionary<string, JsonElement> _fields = [];
    private readonly FieldErrors _errors;

    public PatchReader(JsonElement body, IReadOnlyCollection<string> allowed, FieldErrors errors)
    {
        _errors = errors;
        if (body.ValueKind != JsonValueKind.Object)
        {
            errors.Add("body", "Must be a JSON object.");
            return;
        }

        foreach (var property in body.EnumerateObject())
        {
            if (allowed.Contains(property.Name))
            {
                _fields[property.Name] = property.Value;
            }
            else
            {
                errors.Add(property.Name, "Unknown field.");
            }
        }
    }

    private enum Presence
    {
        Absent,
        Null,
        Value,
    }

    public Change<string?> Text(string name) => Find(name, out var element) switch
    {
        Presence.Absent => default,
        Presence.Null => new(true, null),
        _ when element.ValueKind == JsonValueKind.String => new(true, element.GetString()),
        _ => Reject<string?>(name, "a string"),
    };

    public Change<long?> Number(string name) => Find(name, out var element) switch
    {
        Presence.Absent => default,
        Presence.Null => new(true, null),
        _ when element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var number) => new(true, number),
        _ => Reject<long?>(name, "an integer"),
    };

    public Change<bool?> Flag(string name) => Find(name, out var element) switch
    {
        Presence.Absent => default,
        Presence.Null => new(true, null),
        _ when element.ValueKind is JsonValueKind.True or JsonValueKind.False => new(true, element.GetBoolean()),
        _ => Reject<bool?>(name, "true or false"),
    };

    public Change<Guid?> Id(string name) => Find(name, out var element) switch
    {
        Presence.Absent => default,
        Presence.Null => new(true, null),
        _ when element.ValueKind == JsonValueKind.String && Guid.TryParse(element.GetString(), out var id) => new(true, id),
        _ => Reject<Guid?>(name, "a UUID"),
    };

    private Presence Find(string name, out JsonElement element)
    {
        if (!_fields.TryGetValue(name, out element))
        {
            return Presence.Absent;
        }

        return element.ValueKind == JsonValueKind.Null ? Presence.Null : Presence.Value;
    }

    private Change<T> Reject<T>(string name, string expected)
    {
        _errors.Add(name, $"Must be {expected}.");
        return default;
    }
}
