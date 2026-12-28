using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Todos;

internal sealed class NoteVersionUseCase(
    ITaskStore tasks,
    IListStore lists,
    INoteVersionStore versions,
    ISessionRepository sessions,
    TimeProvider time) : INoteVersionUseCase
{
    public async Task<TodoResult<IReadOnlyList<NoteVersionResponse>>> ListAsync(
        Actor actor, Guid taskId, CancellationToken cancellationToken)
    {
        if (await tasks.FindAsync(actor.UserId, taskId, cancellationToken) is not { } task
            || await InTrashAsync(actor, task, cancellationToken))
        {
            return TodoResults.NotFound<IReadOnlyList<NoteVersionResponse>>();
        }

        var names = (await sessions.ListForUserAsync(actor.UserId, cancellationToken)).ToDictionary(session => session.Id.ToString("D"), session => session.DeviceName);
        var found = await versions.ListAsync(actor.UserId, taskId, cancellationToken);
        return TodoResults.Ok<IReadOnlyList<NoteVersionResponse>>(
            found.Select(version => ToResponse(version, names.GetValueOrDefault(version.Device))).ToList());
    }

    public async Task<TodoResult<TaskResponse>> RestoreAsync(
        Actor actor, Guid taskId, Guid versionId, CancellationToken cancellationToken)
    {
        if (await tasks.FindForUpdateAsync(actor.UserId, taskId, cancellationToken) is not { } task
            || await InTrashAsync(actor, task, cancellationToken)
            || await versions.FindAsync(actor.UserId, taskId, versionId, cancellationToken) is not { } version)
        {
            return TodoResults.NotFound<TaskResponse>();
        }

        task.RestoreNote(version, time.StorageNow(), actor.Device);
        versions.Remove(version);
        await tasks.SaveAsync(cancellationToken);
        return TodoResults.Ok(TodoMapper.ToResponse(task));
    }

    private static NoteVersionResponse ToResponse(NoteVersion version, string? deviceName) =>
        new(version.Id, version.Text, version.ChangedAt, version.Device, deviceName, version.ExpiresAt);

    /// <summary>Im Papierkorb heisst: die Aufgabe ist geloescht oder ihre Liste ist es.</summary>
    private async Task<bool> InTrashAsync(Actor actor, StoredTask task, CancellationToken cancellationToken) =>
        task.Deleted.Value
        || (task.ListId.Value is { } listId
            && await lists.FindAsync(actor.UserId, listId, cancellationToken) is not { Deleted.Value: false });
}
