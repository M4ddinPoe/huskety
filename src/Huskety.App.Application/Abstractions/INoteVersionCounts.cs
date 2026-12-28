namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Die vom Server gemeldete Zahl aufgehobener Notizfassungen je Aufgabe (Sync-Feld <c>noteVersionCount</c>).
/// Lokal gespeichert, damit der Hinweis auch offline stimmt. Die App schreibt den Wert nie selbst.
/// </summary>
public interface INoteVersionCounts
{
    /// <summary>Die Zahl der Fassungen, 0 ohne Eintrag.</summary>
    Task<int> GetAsync(Guid taskId, CancellationToken cancellationToken);
}
