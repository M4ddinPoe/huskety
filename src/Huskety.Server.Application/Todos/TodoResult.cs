namespace Huskety.Server.Application.Todos;

/// <summary>Ergebnis eines Aufrufs. Bei <see cref="TodoOutcome.Invalid"/> nennt <see cref="Errors"/> die Felder. Erzeugt ueber <see cref="TodoResults"/>.</summary>
public sealed record TodoResult<T>(TodoOutcome Outcome, T? Value = default, IReadOnlyDictionary<string, string[]>? Errors = null);
