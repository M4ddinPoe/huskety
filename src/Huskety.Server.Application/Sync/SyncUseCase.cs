using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

internal sealed class SyncUseCase(IFolderStore folders, IListStore lists, ITaskStore tasks, ISyncStore sync, TimeProvider time)
    : ISyncUseCase
{
    private const int _defaultPage = 100;
    private const int _maxPage = 500;
    private const int _deviceMaxLength = 64;

    public async Task<TodoResult<PushResponse>> PushAsync(Actor actor, PushRequest request, CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        if (string.IsNullOrWhiteSpace(request.DeviceId) || request.DeviceId.Length > _deviceMaxLength)
        {
            errors.Add("deviceId", $"Must have 1 to {_deviceMaxLength} characters.");
        }

        if (request.Changes is null || request.Changes.Count > SyncKinds.MaxPushChanges)
        {
            errors.Add("changes", $"Must contain at most {SyncKinds.MaxPushChanges} changes.");
        }
        else if (request.Changes.Any(change => change is null || change.ChangeId == Guid.Empty || change.Id == Guid.Empty || change.ChangedAt == default))
        {
            errors.Add("changes", "Every change needs a changeId, an id and a changedAt.");
        }
        else if (request.Changes.Any(change => !InStorageRange(change.ChangedAt)))
        {
            errors.Add("changes", "Every changedAt must lie within the years 0002 to 9998 (UTC).");
        }

        if (errors.Any)
        {
            return errors.ToResult<PushResponse>();
        }

        await using var transaction = await sync.BeginAsync(actor.UserId, cancellationToken);
        var run = new PushRun(actor.UserId, request.DeviceId, new SyncKindSet(folders, lists, tasks, sync, time), sync, time.StorageNow());
        var results = await run.RunAsync(request.Changes!, cancellationToken);
        await sync.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TodoResults.Ok(new PushResponse(results));
    }

    /// <summary>Eine Tagesspanne Abstand zu den Grenzen: Umrechnung nach UTC und Kuerzen koennen so nicht ueberlaufen.</summary>
    private static bool InStorageRange(DateTimeOffset value) =>
        value.UtcTicks > TimeSpan.TicksPerDay && value.UtcTicks < DateTime.MaxValue.Ticks - TimeSpan.TicksPerDay;

    public async Task<TodoResult<PullResponse>> PullAsync(Actor actor, long? cursor, int? limit, CancellationToken cancellationToken)
    {
        var start = cursor ?? 0;
        var size = limit ?? _defaultPage;
        var errors = new FieldErrors();
        if (start < 0)
        {
            errors.Add("cursor", "Must not be negative.");
        }

        if (size is < 1 or > _maxPage)
        {
            errors.Add("limit", $"Must be between 1 and {_maxPage}.");
        }

        if (errors.Any)
        {
            return errors.ToResult<PullResponse>();
        }

        // Ein Cursor unter dem Stichtag hat Loeschmarkierungen verpasst: das Geraet muss ab 0 neu beginnen.
        if (await NeedsResetAsync(actor.UserId, start, cancellationToken))
        {
            return TodoResults.Ok(new PullResponse([], 0, false, true));
        }

        var response = await ReadAsync(actor.UserId, start, size, cancellationToken);
        // Die Pflege kann zwischen Pruefung und Lesen Loeschspuren entfernt haben: erneut pruefen, sonst gingen deren
        // "purged"-Markierungen verloren. Spaetere Pflege betrifft nur schon gelesene Seiten.
        return await NeedsResetAsync(actor.UserId, start, cancellationToken)
            ? TodoResults.Ok(new PullResponse([], 0, false, true))
            : TodoResults.Ok(response);
    }

    private async Task<bool> NeedsResetAsync(Guid ownerId, long start, CancellationToken cancellationToken) =>
        start > 0 && start < await sync.PrunedUpToAsync(ownerId, cancellationToken);

    private async Task<PullResponse> ReadAsync(Guid ownerId, long start, int size, CancellationToken cancellationToken)
    {
        var entries = await sync.EntriesAfterAsync(ownerId, start, size + 1, cancellationToken);
        var page = entries.Take(size).ToList();
        var kinds = new SyncKindSet(folders, lists, tasks, sync, time);
        var changes = page.SelectMany(entry => entry.Item is { } item ? kinds.Read(item) : []).ToList();
        return new PullResponse(changes, page.Count == 0 ? start : page[^1].Number, entries.Count > size, false);
    }
}
