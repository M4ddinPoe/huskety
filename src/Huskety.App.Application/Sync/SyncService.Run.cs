using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Sync;

internal sealed partial class SyncService
{
    private static readonly IReadOnlySet<FieldRef> _noForcedFields = new HashSet<FieldRef>();

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await _credentials.GetAsync(cancellationToken) is not { } credentials)
        {
            return;
        }

        if (await AwaitsChoiceAsync(credentials, cancellationToken))
        {
            return;
        }

        Update(_status with { IsSyncing = true });
        var error = await PushAllAsync(credentials, cancellationToken);
        var discarded = await DiscardFinalAsync(cancellationToken);
        if (error == SyncErrorKind.None)
        {
            error = await PullAllAsync(credentials, _noForcedFields, null, cancellationToken);
        }

        if (error == SyncErrorKind.None)
        {
            error = await RestoreDiscardedAsync(credentials, cancellationToken);
        }

        await FinishAsync(credentials, error, discarded, cancellationToken);
    }

    /// <summary>Abgelehnte Aenderungen landen dauerhaft in der Liste "Nicht abgeglichen" (siehe <see cref="ISyncStore.AcknowledgeAsync"/>).</summary>
    private async Task<SyncErrorKind> PushAllAsync(SyncCredentials credentials, CancellationToken cancellationToken)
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
                return await FailureAsync(result.Failure, credentials, cancellationToken);
            }

            var answered = result.Value!.Results.Select(item => item.ChangeId).ToHashSet();
            if (!batch.All(change => answered.Contains(change.ChangeId)))
            {
                return SyncErrorKind.Server;
            }

            await _store.AcknowledgeAsync(result.Value.Results, cancellationToken);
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
                return await FailureAsync(result.Failure, credentials, cancellationToken);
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
                _remoteChanged = true;
                cursor = 0;
                continue;
            }

            var save = start is null ? page.NextCursor : (long?)null;
            _remoteChanged |= await _store.ApplyPullAsync(credentials.Key, page.Changes, save, _devices.DeviceId, forced, cancellationToken);
            cursor = page.NextCursor;
            if (!page.HasMore)
            {
                return SyncErrorKind.None;
            }
        }
    }

    /// <summary>Abgelehnte Aenderungen mit endgueltigem Grund sind nicht mehr zu retten: Sie gelten als verworfen, der Nutzer bekommt einen Hinweis.</summary>
    private async Task<List<SyncRejection>> DiscardFinalAsync(CancellationToken cancellationToken)
    {
        var final = (await _store.GetRejectedAsync(cancellationToken)).Where(rejection => rejection.IsFinal).ToList();
        foreach (var rejection in final)
        {
            await _store.DiscardAsync(rejection, cancellationToken);
        }

        return final;
    }

    /// <summary>
    /// Verworfene Aenderungen nehmen den Serverstand ihres Feldes an. Das Merken liegt in der Datenbank, ein Abbruch
    /// (Netz, Neustart) verliert es also nicht: Der naechste Lauf holt den Serverstand nach.
    /// </summary>
    private async Task<SyncErrorKind> RestoreDiscardedAsync(SyncCredentials credentials, CancellationToken cancellationToken)
    {
        var discarded = await _store.GetDiscardedAsync(cancellationToken);
        if (discarded.Count == 0)
        {
            return SyncErrorKind.None;
        }

        var error = await PullAllAsync(credentials, discarded.Select(Forced).ToHashSet(), 0, cancellationToken);
        if (error == SyncErrorKind.None)
        {
            await _store.CompleteDiscardAsync(discarded, cancellationToken);
        }

        return error;
    }

    /// <summary>Ein abgelehntes Endgueltig-Loeschen setzt den ganzen Eintrag auf den Serverstand zurueck, jede andere Ablehnung nur ihr Feld.</summary>
    private static FieldRef Forced(SyncRejection rejection) =>
        new(rejection.Kind, rejection.Id, rejection.Field == SyncKinds.PurgedField ? FieldRef.AllFields : rejection.Field);

    private async Task<SyncErrorKind> FailureAsync(
        ApiFailure failure, SyncCredentials used, CancellationToken cancellationToken)
    {
        if (failure == ApiFailure.Unauthorized)
        {
            // Nur die Sitzung sperren, deren Token abgelehnt wurde; eine inzwischen neue Anmeldung bleibt unberuehrt.
            return await _credentials.ExpireAsync(used, cancellationToken) ? SyncErrorKind.SessionExpired : SyncErrorKind.Network;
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
        SyncCredentials credentials, SyncErrorKind error, List<SyncRejection> discarded, CancellationToken cancellationToken)
    {
        if (error == SyncErrorKind.None)
        {
            await _store.SaveLastSyncAsync(credentials.Key, _time.GetUtcNow(), cancellationToken);
        }

        var pending = await _store.CountPendingAsync(cancellationToken) > 0;
        var last = (await _store.GetCheckpointAsync(credentials.Key, cancellationToken)).LastSyncAt;
        var unsynced = (await _store.GetRejectedAsync(cancellationToken)).Count;
        Update(new SyncStatus(StateOf(error, pending), false, last, error, unsynced));
        if (discarded.Count > 0)
        {
            Discarded?.Invoke(this, discarded);
        }
    }
}
