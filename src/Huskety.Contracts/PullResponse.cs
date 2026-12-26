namespace Huskety.Contracts;

/// <summary>
/// Abgeholte Aenderungen. <c>NextCursor</c> ist der Cursor fuer den naechsten Abruf, <c>HasMore</c> meldet weitere Daten.
/// <c>Reset</c> heisst: Der Cursor ist zu alt, die App verwirft ihren Bestand und holt ab Cursor 0 neu (<c>Changes</c> ist dann leer).
/// </summary>
public sealed record PullResponse(IReadOnlyList<PulledChange> Changes, long NextCursor, bool HasMore, bool Reset);
