namespace Huskety.App.Application.Notes;

/// <summary>Ergebnis eines Aufrufs fuer Notizfassungen.</summary>
public enum NoteVersionStatus
{
    Ok,

    /// <summary>Kein Server erreichbar, kein Konto oder Anmeldung abgelaufen: Fassungen gibt es nur mit Verbindung.</summary>
    Offline,

    /// <summary>Aufgabe oder Fassung gibt es auf dem Server nicht (mehr), z. B. abgelaufen oder im Papierkorb.</summary>
    NotFound,

    Failed,
}
