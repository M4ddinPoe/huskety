namespace Huskety.Server.Application.Todos;

/// <summary>Erzeugt <see cref="TodoResult{T}"/>.</summary>
public static class TodoResults
{
    public static TodoResult<T> Ok<T>(T value) => new(TodoOutcome.Ok, value);

    public static TodoResult<T> Created<T>(T value) => new(TodoOutcome.Created, value);

    public static TodoResult<T> NotFound<T>() => new(TodoOutcome.NotFound);

    public static TodoResult<T> Conflict<T>() => new(TodoOutcome.Conflict);

    public static TodoResult<T> Invalid<T>(IReadOnlyDictionary<string, string[]> errors) => new(TodoOutcome.Invalid, default, errors);
}
