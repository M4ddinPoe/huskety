using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Notes;

internal sealed class NoteVersionService(
    ISyncCredentials credentials,
    INoteVersionApi api,
    INoteVersionCounts counts,
    ISyncService sync) : INoteVersionService
{
    public Task<int> CountAsync(Guid taskId, CancellationToken cancellationToken) => counts.GetAsync(taskId, cancellationToken);

    public async Task<NoteVersionList> ListAsync(Guid taskId, CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new NoteVersionList(NoteVersionStatus.Offline, []);
        }

        var result = await api.ListNoteVersionsAsync(access.Server, access.Token, taskId, cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            return new NoteVersionList(await StatusOfAsync(access, result.Failure, cancellationToken), []);
        }

        var versions = result.Value
            .OrderByDescending(version => version.ChangedAt)
            .Select(version => new NoteVersionDto(version.Id, version.Text, version.ChangedAt, version.DeviceName, version.ExpiresAt))
            .ToList();
        return new NoteVersionList(NoteVersionStatus.Ok, versions);
    }

    public async Task<NoteVersionStatus> RestoreAsync(Guid taskId, Guid versionId, CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return NoteVersionStatus.Offline;
        }

        // Vorher abgleichen, damit ein lokal gespeicherter Entwurf vor der Wiederherstellung beim Server ankommt und dort
        // als Fassung erhalten bleibt, statt die wiederhergestellte Notiz spaeter zu ueberschreiben.
        await sync.SyncNowAsync(cancellationToken);
        var result = await api.RestoreNoteVersionAsync(access.Server, access.Token, taskId, versionId, cancellationToken);
        if (!result.IsSuccess)
        {
            return await StatusOfAsync(access, result.Failure, cancellationToken);
        }

        // Die wiederhergestellte Notiz hat einen neuen Zeitstempel des Servers und kommt mit dem naechsten Abholen an.
        await sync.SyncNowAsync(cancellationToken);
        return NoteVersionStatus.Ok;
    }

    private async Task<NoteVersionStatus> StatusOfAsync(SyncCredentials access, ApiFailure failure, CancellationToken cancellationToken)
    {
        switch (failure)
        {
            case ApiFailure.Network:
                return NoteVersionStatus.Offline;
            case ApiFailure.Unauthorized:
                await credentials.ExpireAsync(access, cancellationToken);
                return NoteVersionStatus.Offline;
            case ApiFailure.NotFound:
                return NoteVersionStatus.NotFound;
            default:
                return NoteVersionStatus.Failed;
        }
    }
}
