using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Sync;

internal sealed partial class SyncService
{
    private static readonly IReadOnlySet<FieldRef> _noForcedFields = new HashSet<FieldRef>();

    // Abgelehnte Felder, deren Serverstand noch fehlt (z. B. Abbruch zwischen Push und Pull); der naechste Lauf holt ihn nach.
    private readonly List<SyncRejection> _unrestored = new();

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await _credentials.GetAsync(cancellationToken) is not { } credentials)
        {
            return;
        }

        Update(_status with { IsSyncing = true });
        var rejections = new List<SyncRejection>();
        var error = await PushAllAsync(credentials, rejections, cancellationToken);
        _unrestored.AddRange(rejections);
        if (error == SyncErrorKind.None)
        {
            error = await PullAllAsync(credentials, _noForcedFields, null, cancellationToken);
        }

        if (error == SyncErrorKind.None && _unrestored.Count > 0)
        {
            error = await RestoreRejectedAsync(credentials, _unrestored, cancellationToken);
        }

        await FinishAsync(credentials, error, rejections, cancellationToken);
    }

    private async Task<SyncErrorKind> PushAllAsync(
        SyncCredentials credentials, List<SyncRejection> rejections, CancellationToken cancellationToken)
    {
        while (true)
        {
            var batch = await _store.PrepareBatchAsync(SyncKinds.MaxPushChanges, cancellationToken);
            if (batch.Count == 0)
            {
                return SyncErrorKind.None;
            }

            var request = new PushRequest(_devices.DeviceId.ToString("D"), batch);
            var result = await _api.PushAsync(credentials.Server, credentials.Token, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return await FailureAsync(result.Failure, cancellationToken);
            }

            var answered = result.Value!.Results.Select(item => item.ChangeId).ToHashSet();
            if (!batch.All(change => answered.Contains(change.ChangeId)))
            {
                return SyncErrorKind.Server;
            }

            rejections.AddRange(await _store.AcknowledgeAsync(result.Value.Results, cancellationToken));
        }
    }

    /// <summary>
    /// Holt alle Seiten ab dem gemerkten Cursor. Mit <paramref name="start"/> (und ohne Speichern des Cursors) wird ein
    /// Durchlauf ab dort gemacht, um abgelehnte Felder auf den Serverstand zu setzen.
    /// </summary>
    private async Task<SyncErrorKind> PullAllAsync(
        SyncCredentials credentials, IReadOnlySet<FieldRef> forced, long? start, CancellationToken cancellationToken)
    {
        var cursor = start ?? (await _store.GetCheckpointAsync(credentials.Key, cancellationToken)).Cursor;
        var resets = 0;
        while (true)
        {
            var result = await _api.PullAsync(credentials.Server, credentials.Token, cursor, cancellationToken);
            if (!result.IsSuccess)
            {
                return await FailureAsync(result.Failure, cancellationToken);
            }

            var page = result.Value!;
            if (page.Reset)
            {
                // Ein einziger Neuanfang je Durchlauf; verlangt der Server gleich wieder einen, stimmt etwas nicht.
                if (resets++ > 0)
                {
                    return SyncErrorKind.Server;
                }

                await _store.ResetAsync(credentials.Key, cancellationToken);
                cursor = 0;
                continue;
            }

            var save = start is null ? page.NextCursor : (long?)null;
            await _store.ApplyPullAsync(credentials.Key, page.Changes, save, _devices.DeviceId, forced, cancellationToken);
            cursor = page.NextCursor;
            if (!page.HasMore)
            {
                return SyncErrorKind.None;
            }
        }
    }

    /// <summary>Abgelehnte Aenderungen verlassen die Warteschlange; die App holt dafuer den Serverstand, damit beide nicht auseinanderlaufen.</summary>
    private async Task<SyncErrorKind> RestoreRejectedAsync(
        SyncCredentials credentials, List<SyncRejection> rejections, CancellationToken cancellationToken)
    {
        var forced = rejections.Select(Forced).ToHashSet();
        var error = await PullAllAsync(credentials, forced, 0, cancellationToken);
        if (error == SyncErrorKind.None)
        {
            rejections.Clear();
        }

        return error;
    }

    /// <summary>Ein abgelehntes Endgueltig-Loeschen setzt den ganzen Eintrag auf den Serverstand zurueck, jede andere Ablehnung nur ihr Feld.</summary>
    private static FieldRef Forced(SyncRejection rejection) =>
        new(rejection.Kind, rejection.Id, rejection.Field == SyncKinds.PurgedField ? FieldRef.AllFields : rejection.Field);

    private async Task<SyncErrorKind> FailureAsync(ApiFailure failure, CancellationToken cancellationToken)
    {
        if (failure == ApiFailure.Unauthorized)
        {
            await _credentials.ExpireAsync(cancellationToken);
            return SyncErrorKind.SessionExpired;
        }

        return failure == ApiFailure.Network ? SyncErrorKind.Network : SyncErrorKind.Server;
    }

    private static SyncState StateOf(SyncErrorKind error, bool pending)
    {
        if (error != SyncErrorKind.None)
        {
            return SyncState.Error;
        }

        return pending ? SyncState.Pending : SyncState.Synced;
    }

    private async Task FinishAsync(
        SyncCredentials credentials, SyncErrorKind error, List<SyncRejection> rejections, CancellationToken cancellationToken)
    {
        if (error == SyncErrorKind.None)
        {
            await _store.SaveLastSyncAsync(credentials.Key, _time.GetUtcNow(), cancellationToken);
        }

        var pending = await _store.CountPendingAsync(cancellationToken) > 0;
        var last = (await _store.GetCheckpointAsync(credentials.Key, cancellationToken)).LastSyncAt;
        Update(new SyncStatus(StateOf(error, pending), false, last, error));
        if (rejections.Count > 0)
        {
            Rejected?.Invoke(this, rejections);
        }
    }
}
