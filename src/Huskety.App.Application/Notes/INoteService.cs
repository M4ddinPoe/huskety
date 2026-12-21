namespace Huskety.App.Application.Notes;

/// <summary>Die Notiz zu einer Aufgabe (Markdown-Text), genau eine je Aufgabe. Wird zuerst lokal gespeichert.</summary>
public interface INoteService
{
    /// <summary>Hoechstzahl Zeichen einer Notiz (etwa eine DIN-A4-Seite).</summary>
    public const int MaxLength = 5000;

    /// <summary>Der Notiztext; leer, wenn es keine Notiz gibt.</summary>
    Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Speichert den Text. Leer oder nur Leerraum heisst "keine Notiz" (die Notiz wird als geloescht markiert).
    /// Gibt zurueck, ob die Aufgabe danach eine Notiz hat. Zu lange Texte werden abgelehnt.
    /// </summary>
    Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken);
}
