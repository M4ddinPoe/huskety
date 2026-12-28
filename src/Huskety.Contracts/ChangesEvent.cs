namespace Huskety.Contracts;

/// <summary>
/// Inhalt des Server-Sent Events <see cref="Name"/> unter <see cref="ApiRoutes.Events"/>: Es gibt Aenderungen bis zur Nummer
/// <c>UpTo</c> (wie <c>seq</c> im Pull). Keine Inhalte; die App holt die Aenderungen ueber den Pull ab.
/// </summary>
public sealed record ChangesEvent(long UpTo)
{
    /// <summary>Name des Ereignisses im Strom (<c>event: changes</c>).</summary>
    public const string Name = "changes";
}
