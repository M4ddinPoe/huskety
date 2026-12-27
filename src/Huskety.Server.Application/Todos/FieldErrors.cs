namespace Huskety.Server.Application.Todos;

/// <summary>Sammelt Fehler je Feld fuer eine Antwort wie <c>ValidationProblemDetails</c>.</summary>
internal sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> _errors = [];

    public bool Any => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        messages.Add(message);
    }

    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());

    public TodoResult<T> ToResult<T>() => TodoResults.Invalid<T>(ToDictionary());
}
