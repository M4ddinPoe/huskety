namespace Huskety.App.Application.Sync;

/// <summary>Aktueller Stand des Abgleichs. <see cref="Error"/> ist nur bei <see cref="SyncState.Error"/> gesetzt.</summary>
public sealed record SyncStatus(SyncState State, bool IsSyncing, DateTimeOffset? LastSyncAt, SyncErrorKind Error)
{
    public static SyncStatus Initial { get; } = new(SyncState.Synced, false, null, SyncErrorKind.None);
}
