namespace Huskety.App.Application.Import;

/// <summary>
/// Import einer Exportdatei. Mit Konto (US-702b) braucht er eine Verbindung: Der Server prueft die Datei vollstaendig und
/// ueberschreibt nichts; danach gleicht die App ab, damit die importierten Eintraege lokal ankommen. Im lokalen Modus (US-702c)
/// prueft die App die Datei mit denselben Regeln selbst und legt alles in SQLite an.
/// </summary>
public interface IImportService
{
    /// <summary>Wahr im lokalen Modus (kein Konto eingerichtet): Der Import geht dann in SQLite statt auf den Server.</summary>
    bool IsLocal { get; }

    /// <summary>Wahr, wenn die Anmeldung des eingerichteten Kontos abgelaufen ist (kein anderes Konto angemeldet).</summary>
    bool IsSessionExpired { get; }

    /// <summary>Wird ausgeloest, wenn sich das Konto aendern kann (Anmelden, Abmelden, Anmeldung abgelaufen).</summary>
    event EventHandler? AccountChanged;

    /// <summary>
    /// Prueft die Datei grob (Groesse, <c>format</c>, <c>formatVersion</c>) und zaehlt Listen und Aufgaben fuer die
    /// Nachfrage. Inhalte der Datei werden nicht gespeichert und nicht geloggt.
    /// </summary>
    ImportPreview Preview(ReadOnlyMemory<byte> file);

    /// <summary>
    /// Mit Konto: sendet die Datei an den Server und gleicht danach ab. Im lokalen Modus: legt die Eintraege in einer
    /// SQLite-Transaktion an, ganz oder gar nicht. Ein Abbruch ueber das Token endet mit <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<ImportOutcome> ImportAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken);
}
