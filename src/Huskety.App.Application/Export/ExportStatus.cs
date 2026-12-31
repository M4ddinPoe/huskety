namespace Huskety.App.Application.Export;

/// <summary>Ergebnis beim Vorbereiten eines Exports (US-701b).</summary>
public enum ExportStatus
{
    /// <summary>Der Export liegt vor und kann gespeichert werden.</summary>
    Ready,

    /// <summary>Mit Konto, aber der Server ist nicht erreichbar; ein lokaler Export waere unvollstaendig und entsteht nicht.</summary>
    Offline,

    /// <summary>Die Anmeldung ist abgelaufen oder das Token wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    Failed,
}
