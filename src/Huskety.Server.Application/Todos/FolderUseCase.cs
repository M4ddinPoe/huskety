using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Todos;

internal sealed class FolderUseCase(IFolderStore folders, IListStore lists, TimeProvider time) : IFolderUseCase
{
    public async Task<TodoResult<Page<FolderResponse>>> ListAsync(
        Actor actor, string? cursor, int? limit, CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        var (after, size) = Paging.Read(cursor, limit, errors);
        if (errors.Any)
        {
            return errors.ToResult<Page<FolderResponse>>();
        }

        var rows = await folders.PageAsync(actor.UserId, after, size + 1, cancellationToken);
        return TodoResults.Ok(Paging.Cut(rows, size, TodoMapper.ToResponse));
    }

    public async Task<TodoResult<FolderResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        await folders.FindAsync(actor.UserId, id, cancellationToken) is { Deleted.Value: false } folder
            ? TodoResults.Ok(TodoMapper.ToResponse(folder))
            : TodoResults.NotFound<FolderResponse>();

    public async Task<TodoResult<FolderResponse>> CreateAsync(
        Actor actor, CreateFolderRequest request, CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        var sortOrder = request.SortOrder ?? now.ToUnixTimeMilliseconds();
        var folder = StoredFolder.Create(request.Id ?? Guid.CreateVersion7(now), actor.UserId, string.Empty, sortOrder, now, actor.Device);
        var errors = new FieldErrors();
        FolderChanges.From(request).Apply(folder, new Stamp(now, actor.Device), errors);
        if (!errors.Any && request.Name is null)
        {
            errors.Add("name", "Is required.");
        }

        if (errors.Any)
        {
            return errors.ToResult<FolderResponse>();
        }

        return await folders.TryAddAsync(folder, cancellationToken)
            ? TodoResults.Created(TodoMapper.ToResponse(folder))
            : TodoResults.Conflict<FolderResponse>();
    }

    public async Task<TodoResult<FolderResponse>> PatchAsync(
        Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken)
    {
        if (await folders.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { Deleted.Value: false } folder)
        {
            return TodoResults.NotFound<FolderResponse>();
        }

        var errors = new FieldErrors();
        FolderChanges.From(patch, errors).Apply(folder, new Stamp(time.StorageNow(), actor.Device), errors);
        if (errors.Any)
        {
            return errors.ToResult<FolderResponse>();
        }

        await folders.SaveAsync(cancellationToken);
        return TodoResults.Ok(TodoMapper.ToResponse(folder));
    }

    public async Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await folders.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { Deleted.Value: false } folder)
        {
            return TodoOutcome.NotFound;
        }

        var now = time.StorageNow();
        folder.MarkDeleted(now, actor.Device);
        foreach (var list in await lists.InFolderAsync(actor.UserId, id, cancellationToken))
        {
            list.MoveToFolder(null, now, actor.Device);
        }

        await folders.SaveAsync(cancellationToken);
        return TodoOutcome.Ok;
    }

    public async Task<TodoResult<FolderResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await folders.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { } folder)
        {
            return TodoResults.NotFound<FolderResponse>();
        }

        if (folder.Deleted.Value)
        {
            folder.Restore(time.StorageNow(), actor.Device);
            await folders.SaveAsync(cancellationToken);
        }

        return TodoResults.Ok(TodoMapper.ToResponse(folder));
    }
}
