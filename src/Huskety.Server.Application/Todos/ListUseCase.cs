using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Todos;

internal sealed class ListUseCase(IListStore lists, IFolderStore folders, ITaskStore tasks, TimeProvider time) : IListUseCase
{
    public async Task<TodoResult<Page<ListResponse>>> ListAsync(
        Actor actor, string? cursor, int? limit, CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        var (after, size) = Paging.Read(cursor, limit, errors);
        if (errors.Any)
        {
            return errors.ToResult<Page<ListResponse>>();
        }

        var rows = await lists.PageAsync(actor.UserId, after, size + 1, cancellationToken);
        return TodoResults.Ok(Paging.Cut(rows, size, TodoMapper.ToResponse));
    }

    public async Task<TodoResult<ListResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        await lists.FindAsync(actor.UserId, id, cancellationToken) is { Deleted.Value: false } list
            ? TodoResults.Ok(TodoMapper.ToResponse(list))
            : TodoResults.NotFound<ListResponse>();

    public async Task<TodoResult<ListResponse>> CreateAsync(Actor actor, CreateListRequest request, CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        var list = StoredList.Create(request.Id ?? Guid.CreateVersion7(now), actor.UserId, string.Empty, now, actor.Device);
        list.MoveTo(now.ToUnixTimeMilliseconds(), now, actor.Device);
        var changes = ListChanges.From(request);
        var errors = new FieldErrors();
        await CheckFolderAsync(actor, changes, errors, cancellationToken);
        changes.Apply(list, new Stamp(now, actor.Device), errors);
        if (request.Name is null)
        {
            errors.Add("name", "Is required.");
        }

        if (errors.Any)
        {
            return errors.ToResult<ListResponse>();
        }

        return await lists.TryAddAsync(list, cancellationToken)
            ? TodoResults.Created(TodoMapper.ToResponse(list))
            : TodoResults.Conflict<ListResponse>();
    }

    public async Task<TodoResult<ListResponse>> PatchAsync(
        Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken)
    {
        if (await lists.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { Deleted.Value: false } list)
        {
            return TodoResults.NotFound<ListResponse>();
        }

        var errors = new FieldErrors();
        var changes = ListChanges.From(patch, errors);
        await CheckFolderAsync(actor, changes, errors, cancellationToken);
        changes.Apply(list, new Stamp(time.StorageNow(), actor.Device), errors);
        if (errors.Any)
        {
            return errors.ToResult<ListResponse>();
        }

        await lists.SaveAsync(cancellationToken);
        return TodoResults.Ok(TodoMapper.ToResponse(list));
    }

    public async Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await lists.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { Deleted.Value: false } list)
        {
            return TodoOutcome.NotFound;
        }

        var now = time.StorageNow();
        foreach (var task in await tasks.InListAsync(actor.UserId, id, cancellationToken))
        {
            task.MarkDeleted(now, actor.Device);
        }

        list.MarkDeleted(now, actor.Device);
        await lists.SaveAsync(cancellationToken);
        return TodoOutcome.Ok;
    }

    public async Task<TodoResult<ListResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await lists.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { } list)
        {
            return TodoResults.NotFound<ListResponse>();
        }

        if (list.Deleted.Value)
        {
            await RestoreCoreAsync(actor, list, cancellationToken);
            await lists.SaveAsync(cancellationToken);
        }

        return TodoResults.Ok(TodoMapper.ToResponse(list));
    }

    /// <summary>Stellt die Aufgaben wieder her, die im selben Augenblick wie die Liste geloescht wurden.</summary>
    private async Task RestoreCoreAsync(Actor actor, StoredList list, CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        var deletedAt = list.Deleted.ChangedAt;
        foreach (var task in await tasks.InListAsync(actor.UserId, list.Id, cancellationToken))
        {
            if (task.Deleted.Value && task.Deleted.ChangedAt == deletedAt)
            {
                task.Restore(now, actor.Device);
            }
        }

        list.Restore(now, actor.Device);
        if (list.FolderId.Value is { } folderId && !await FolderExistsAsync(actor, folderId, cancellationToken))
        {
            list.MoveToFolder(null, now, actor.Device);
        }
    }

    private async Task CheckFolderAsync(Actor actor, ListChanges changes, FieldErrors errors, CancellationToken cancellationToken)
    {
        if (changes.FolderId is { Present: true, Value: { } folderId } && !await FolderExistsAsync(actor, folderId, cancellationToken))
        {
            errors.Add("folderId", "Folder not found.");
        }
    }

    private async Task<bool> FolderExistsAsync(Actor actor, Guid folderId, CancellationToken cancellationToken) =>
        await folders.FindAsync(actor.UserId, folderId, cancellationToken) is { Deleted.Value: false };
}
