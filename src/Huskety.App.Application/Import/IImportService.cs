namespace Huskety.App.Application.Import;

/// <summary>
/// Import einer Exportdatei in das angemeldete Konto (US-702b), nur mit Konto und Verbindung. Der Server prueft die Datei
/// vollstaendig und ueberschreibt nichts; danach gleicht die App ab, damit die importierten Eintraege lokal ankommen.
/// </summary>
public interface IImportService
{
    /// <summary>Wahr, wenn ein Konto eingerichtet ist (angemeldet oder Anmeldung abgelaufen); im lokalen Modus gibt es keinen Import.</summary>
    bool IsAvailable { get; }

    /// <summary>Wahr, wenn die Anmeldung des eingerichteten Kontos abgelaufen ist (kein anderes Konto angemeldet).</summary>
    bool IsSessionExpired { get; }

    /// <summary>Wird ausgeloest, wenn sich <see cref="IsAvailable"/> aendern kann.</summary>
    event EventHandler? AvailabilityChanged;

    /// <summary>
    /// Prueft die Datei grob ohne Server (Groesse, <c>format</c>, <c>formatVersion</c>) und zaehlt Listen und Aufgaben fuer die
    /// Nachfrage. Inhalte der Datei werden nicht gespeichert und nicht geloggt.
    /// </summary>
    ImportPreview Preview(ReadOnlyMemory<byte> file);

    /// <summary>Sendet die Datei an den Server und gleicht danach ab. Ein Abbruch ueber das Token endet mit <see cref="OperationCanceledException"/>.</summary>
    Task<ImportOutcome> ImportAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken);
}
