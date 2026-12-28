using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;

namespace Huskety.Server.Application.Todos;

internal sealed class TaskUseCase(
    ITaskStore tasks,
    IListStore lists,
    IUserRepository users,
    HusketySettings settings,
    TimeProvider time) : ITaskUseCase
{
    private const string _inbox = "inbox";

    public async Task<TodoResult<Page<TaskResponse>>> ListAsync(Actor actor, TaskQuery query, CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        var (after, size) = Paging.Read(query.Cursor, query.Limit, errors);
        var filter = await ReadFilterAsync(actor, query, errors, cancellationToken);
        if (errors.Any)
        {
            return errors.ToResult<Page<TaskResponse>>();
        }

        var rows = await tasks.PageAsync(actor.UserId, filter, after, size + 1, cancellationToken);
        return TodoResults.Ok(Paging.Cut(rows, size, TodoMapper.ToResponse));
    }

    public async Task<TodoResult<TaskResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        await tasks.FindAsync(actor.UserId, id, cancellationToken) is { } task && !await InTrashAsync(actor, task, cancellationToken)
            ? TodoResults.Ok(TodoMapper.ToResponse(task))
            : TodoResults.NotFound<TaskResponse>();

    /// <summary>Im Papierkorb heisst: die Aufgabe ist geloescht oder ihre Liste ist es.</summary>
    private async Task<bool> InTrashAsync(Actor actor, StoredTask task, CancellationToken cancellationToken) =>
        task.Deleted.Value
        || (task.ListId.Value is { } listId && !await ListExistsAsync(actor, listId, cancellationToken));

    public async Task<TodoResult<TaskResponse>> CreateAsync(Actor actor, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        var task = StoredTask.Create(request.Id ?? Guid.CreateVersion7(now), actor.UserId, string.Empty, now, actor.Device);
        task.MoveTo(now.ToUnixTimeMilliseconds(), now, actor.Device);
        var changes = TaskChanges.From(request);
        var errors = new FieldErrors();
        await CheckListAsync(actor, changes, errors, cancellationToken);
        changes.Apply(task, new Stamp(now, actor.Device), errors);
        if (request.Title is null)
        {
            errors.Add("title", "Is required.");
        }

        if (errors.Any)
        {
            return errors.ToResult<TaskResponse>();
        }

        return await tasks.TryAddAsync(task, cancellationToken)
            ? TodoResults.Created(TodoMapper.ToResponse(task))
            : TodoResults.Conflict<TaskResponse>();
    }

    public async Task<TodoResult<TaskResponse>> PatchAsync(
        Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken)
    {
        if (await tasks.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { } task
            || await InTrashAsync(actor, task, cancellationToken))
        {
            return TodoResults.NotFound<TaskResponse>();
        }

        var errors = new FieldErrors();
        var changes = TaskChanges.From(patch, errors);
        await CheckListAsync(actor, changes, errors, cancellationToken);
        changes.Apply(task, new Stamp(time.StorageNow(), actor.Device), errors);
        if (errors.Any)
        {
            return errors.ToResult<TaskResponse>();
        }

        await tasks.SaveAsync(cancellationToken);
        return TodoResults.Ok(TodoMapper.ToResponse(task));
    }

    public async Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await tasks.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { } task
            || await InTrashAsync(actor, task, cancellationToken))
        {
            return TodoOutcome.NotFound;
        }

        task.MarkDeleted(time.StorageNow(), actor.Device);
        await tasks.SaveAsync(cancellationToken);
        return TodoOutcome.Ok;
    }

    public async Task<TodoResult<TaskResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        if (await tasks.FindForUpdateAsync(actor.UserId, id, cancellationToken) is not { } task)
        {
            return TodoResults.NotFound<TaskResponse>();
        }

        if (task.Deleted.Value)
        {
            var now = time.StorageNow();
            if (task.ListId.Value is { } listId && !await ListExistsAsync(actor, listId, cancellationToken))
            {
                task.MoveToList(null, now, actor.Device);
            }

            task.Restore(now, actor.Device);
            await tasks.SaveAsync(cancellationToken);
        }

        return TodoResults.Ok(TodoMapper.ToResponse(task));
    }

    private async Task<TaskFilter> ReadFilterAsync(Actor actor, TaskQuery query, FieldErrors errors, CancellationToken cancellationToken)
    {
        Guid? listId = null;
        var inboxOnly = string.Equals(query.List, _inbox, StringComparison.OrdinalIgnoreCase);
        if (query.List is not null && !inboxOnly)
        {
            listId = Guid.TryParse(query.List, out var parsed) ? parsed : null;
            if (listId is null)
            {
                errors.Add("list", "Must be a list id or 'inbox'.");
            }
        }

        var (onOrBefore, overdueAt) = await ReadDueAsync(actor, query.Due, errors, cancellationToken);
        return new TaskFilter(listId, inboxOnly, onOrBefore, overdueAt);
    }

    private async Task<(DateOnly? OnOrBefore, DateTime? OverdueAt)> ReadDueAsync(
        Actor actor, string? due, FieldErrors errors, CancellationToken cancellationToken)
    {
        if (due is null)
        {
            return (null, null);
        }

        var today = string.Equals(due, "today", StringComparison.OrdinalIgnoreCase);
        if (!today && !string.Equals(due, "overdue", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("due", "Must be 'today' or 'overdue'.");
            return (null, null);
        }

        var user = await users.FindByIdAsync(actor.UserId, cancellationToken);
        var zone = TimeZones.Effective(user?.TimeZone, settings.DefaultTimeZone);
        var local = TimeZoneInfo.ConvertTime(time.StorageNow(), zone).DateTime;
        return today ? (DateOnly.FromDateTime(local), null) : (null, local);
    }

    private async Task CheckListAsync(Actor actor, TaskChanges changes, FieldErrors errors, CancellationToken cancellationToken)
    {
        if (changes.ListId is { Present: true, Value: { } listId } && !await ListExistsAsync(actor, listId, cancellationToken))
        {
            errors.Add("listId", "List not found.");
        }
    }

    private async Task<bool> ListExistsAsync(Actor actor, Guid listId, CancellationToken cancellationToken) =>
        await lists.FindAsync(actor.UserId, listId, cancellationToken) is { Deleted.Value: false };
}
