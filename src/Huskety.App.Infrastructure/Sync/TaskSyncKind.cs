using System.Text.Json;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

internal sealed class TaskSyncKind(SqliteRepository<TodoTask> repository) : SyncKind<TodoTask>(repository)
{
    private static readonly Guid _inboxId = TodoList.InboxIdFor(LocalUser.Id);

    public override string Kind => SyncKinds.Task;

    protected override bool IsInbox(TodoTask entity) => false;

    protected override bool IsPurged(TodoTask entity) => entity.IsPurged;

    protected override TodoTask Create(Guid id, DateTimeOffset at) => new(
        id, at, new(_inboxId, Never), new(string.Empty, Never), new(null, Never), new(null, Never), new(false, Never),
        new(Recurrence.None, at), new(0, Never), new(false, Never), new(string.Empty, Never), new(null, Never));

    protected override TodoTask Apply(TodoTask task, string field, JsonElement value, Stamp stamp) => field switch
    {
        "title" when SyncJson.TryString(value, out var title) => task with { Title = stamp.Merge(task.Title, title) },
        "note" when SyncJson.TryOptionalString(value, out var note) =>
            task with { Note = stamp.Merge(task.Note, note ?? string.Empty) },
        "listId" when SyncJson.TryOptionalId(value, out var list) => task with { ListId = stamp.Merge(task.ListId, list ?? _inboxId) },
        "dueDate" when SyncJson.TryDate(value, out var date) => task with { DueDate = stamp.Merge(task.DueDate, date) },
        "dueTime" when SyncJson.TryTime(value, out var time) => task with { DueTime = stamp.Merge(task.DueTime, time) },
        "reminderAt" when SyncJson.TryMoment(value, out var at) => task with { ReminderAt = stamp.Merge(task.ReminderAt, at) },
        "completed" when SyncJson.TryBool(value, out var done) => task with { Completed = stamp.Merge(task.Completed, done) },
        "sortOrder" when SyncJson.TryLong(value, out var order) => task with { SortOrder = stamp.Merge(task.SortOrder, order) },
        SyncKinds.DeletedField when SyncJson.TryBool(value, out var deleted) =>
            task with { Deleted = stamp.Merge(task.Deleted, deleted) },
        _ => task,
    };

    protected override TodoTask Purge(TodoTask task, Stamp stamp) => task with
    {
        Title = new(string.Empty, stamp.At, stamp.Device),
        Note = new(string.Empty, stamp.At, stamp.Device),
        ReminderAt = new(null, stamp.At, stamp.Device),
        Deleted = stamp.Merge(task.Deleted, true),
    };

    protected override IEnumerable<(string Field, JsonElement Value, DateTimeOffset At)> Read(TodoTask task)
    {
        yield return ("title", SyncJson.Of(task.Title.Value), task.Title.UpdatedAt);
        yield return ("note", SyncJson.Of(task.Note.Value.Length == 0 ? null : task.Note.Value), task.Note.UpdatedAt);
        yield return ("listId", SyncJson.OfId(task.ListId.Value == _inboxId ? null : task.ListId.Value), task.ListId.UpdatedAt);
        yield return ("dueDate", SyncJson.OfDate(task.DueDate.Value), task.DueDate.UpdatedAt);
        yield return ("dueTime", SyncJson.OfTime(task.DueTime.Value), task.DueTime.UpdatedAt);
        yield return ("reminderAt", SyncJson.OfMoment(task.ReminderAt.Value), task.ReminderAt.UpdatedAt);
        yield return ("completed", SyncJson.Of(task.Completed.Value), task.Completed.UpdatedAt);
        yield return ("sortOrder", SyncJson.Of(task.SortOrder.Value), task.SortOrder.UpdatedAt);
        yield return (SyncKinds.DeletedField, SyncJson.Of(task.Deleted.Value), task.Deleted.UpdatedAt);
    }
}
