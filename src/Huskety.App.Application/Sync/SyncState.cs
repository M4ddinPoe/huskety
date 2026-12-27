namespace Huskety.App.Application.Sync;

/// <summary>Stand des Abgleichs, wie ihn das Symbol im Banner zeigt.</summary>
public enum SyncState
{
    /// <summary>Alles ist uebertragen.</summary>
    Synced,

    /// <summary>Es gibt lokale Aenderungen, die noch nicht beim Server sind.</summary>
    Pending,

    /// <summary>Der letzte Abgleich ist fehlgeschlagen.</summary>
    Error,
}
