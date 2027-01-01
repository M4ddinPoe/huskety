namespace Huskety.App.Application.Import;

/// <summary>Ergebnis beim Pruefen und beim Senden einer Importdatei (US-702b).</summary>
public enum ImportStatus
{
    /// <summary>Die Datei ist lesbar und kann gesendet werden bzw. wurde importiert.</summary>
    Ok,

    /// <summary>Kein gueltiger Export: kaputtes JSON, falsches <c>format</c>, fehlende oder ungueltige Felder.</summary>
    Invalid,

    /// <summary>Die <c>formatVersion</c> der Datei kennt der Server (bzw. im lokalen Modus die App) nicht.</summary>
    UnsupportedVersion,

    /// <summary>Die Datei ist groesser als 20 MB.</summary>
    TooLarge,

    /// <summary>Der Server ist nicht erreichbar; ohne Verbindung gibt es keinen Import.</summary>
    Offline,

    /// <summary>Kein Konto, die Anmeldung ist abgelaufen oder das Token wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    /// <summary>Waehrend des Imports wurde das Konto gewechselt oder abgemeldet; die Antwort wird verworfen.</summary>
    AccountChanged,

    /// <summary>Der Server verlangt zuerst einen Passwortwechsel.</summary>
    PasswordChangeRequired,

    Failed,
}
