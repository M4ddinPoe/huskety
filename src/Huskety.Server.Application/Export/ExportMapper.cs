using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Domain.Todos;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Export;

/// <summary>Bildet die Eintraege des Servers auf das Exportformat ab. Verweise zeigen nur auf Eintraege desselben Exports.</summary>
internal static class ExportMapper
{
    private const string _inboxName = "Inbox";

    /// <summary>Kennung des Eingangs, dieselbe wie in der App. Der Server kennt den Eingang nur als Aufgaben ohne Liste.</summary>
    public static Guid InboxId { get; } = TodoList.InboxIdFor(LocalUser.Id);

    public static ExportList Inbox(DateTimeOffset createdAt) => new(
        InboxId, _inboxName, IsInbox: true, FolderId: null, Color: null, Icon: null, SortModes.Manual, SortOrder: 0,
        createdAt.UtcDateTime, createdAt.UtcDateTime);

    public static ExportFolder ToExport(StoredFolder folder) =>
        new(folder.Id, folder.Name.Value, folder.SortOrder.Value, folder.CreatedAt.UtcDateTime, folder.UpdatedAt.UtcDateTime);

    /// <summary>Ein Ordner, der nicht im Export steht (etwa im Papierkorb), wird wie in der REST-API zu "kein Ordner".</summary>
    public static ExportList ToExport(StoredList list, IReadOnlySet<Guid> folderIds) => new(
        list.Id,
        list.Name.Value,
        IsInbox: false,
        list.FolderId.Value is { } folderId && folderIds.Contains(folderId) ? folderId : null,
        list.Color.Value,
        list.Icon.Value,
        list.SortMode.Value,
        list.SortOrder.Value,
        list.CreatedAt.UtcDateTime,
        list.UpdatedAt.UtcDateTime);

    /// <summary>Aufgaben ohne Liste oder mit einer Liste, die nicht im Export steht, gehoeren zum Eingang.</summary>
    public static ExportTask ToExport(StoredTask task, IReadOnlySet<Guid> listIds) => new(
        task.Id,
        task.ListId.Value is { } listId && listIds.Contains(listId) ? listId : InboxId,
        task.Title.Value,
        task.Note.Value,
        Fields.FormatDate(task.DueDate.Value),
        Fields.FormatTime(task.DueTime.Value),
        Fields.FormatReminder(task.ReminderAt.Value),
        task.Completed.Value,
        task.Completed.Value ? task.Completed.ChangedAt.UtcDateTime : null,
        task.SortOrder.Value,
        task.CreatedAt.UtcDateTime,
        task.UpdatedAt.UtcDateTime);
}
