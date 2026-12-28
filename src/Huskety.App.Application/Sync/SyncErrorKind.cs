namespace Huskety.App.Application.Sync;

/// <summary>Grund eines fehlgeschlagenen Abgleichs. Die Oberflaeche uebersetzt ihn; Texte vom Server werden nie angezeigt.</summary>
public enum SyncErrorKind
{
    None,

    /// <summary>Der Server ist nicht erreichbar.</summary>
    Network,

    /// <summary>Die Anmeldung ist abgelaufen.</summary>
    SessionExpired,

    /// <summary>Der Server hat unerwartet geantwortet.</summary>
    Server,
}
