namespace Huskety.App.Application.Sync;

/// <summary>
/// Aktueller Stand des Abgleichs. <see cref="Error"/> ist nur bei <see cref="SyncState.Error"/> gesetzt,
/// <see cref="Unsynced"/> ist die Zahl der abgelehnten Aenderungen, ueber die der Nutzer noch entscheiden muss.
/// <see cref="LocalTasks"/> ist gesetzt, solange der Abgleich auf die Wahl "uebernehmen" oder "verwerfen" wartet (US-409),
/// und nennt die Zahl der lokalen Aufgaben.
/// </summary>
public sealed record SyncStatus(
    SyncState State, bool IsSyncing, DateTimeOffset? LastSyncAt, SyncErrorKind Error, int Unsynced = 0, int? LocalTasks = null)
{
    public static SyncStatus Initial { get; } = new(SyncState.Synced, false, null, SyncErrorKind.None);
}
