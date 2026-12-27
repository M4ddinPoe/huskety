namespace Huskety.Contracts;

/// <summary>Je Aenderung ein Ergebnis, in der Reihenfolge der Anfrage.</summary>
public sealed record PushResponse(IReadOnlyList<ChangeResult> Results);
