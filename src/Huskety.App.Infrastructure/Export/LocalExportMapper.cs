using Huskety.App.Infrastructure.Sync;
using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Export;

/// <summary>
/// Bildet die lokalen Eintraege auf das Exportformat ab, mit denselben Werten wie der Abgleich: Farbe als Schluessel,
/// Symbol als Lucide-Name, leere Notiz als <c>null</c>. Nur lokale Felder (Aufgeklappt, Wiederholung) fehlen.
/// </summary>
internal static class LocalExportMapper
{
    private const string _inboxName = "Inbox";
    private const int _versionByte = 6;
    private const int _variantByte = 8;

    public static ExportFolder ToExport(Folder folder) => new(
        folder.Id,
        folder.Title.Value,
        folder.SortOrder.Value,
        folder.CreatedAt.UtcDateTime,
        Latest(folder.CreatedAt, folder.Title.UpdatedAt, folder.SortOrder.UpdatedAt, folder.Deleted.UpdatedAt));

    /// <summary>
    /// Kennung des Eingangs im Export. Die feste Kennung des Eingangs ist aus einem Hash abgeleitet und keine UUIDv7; der Import
    /// (Server und App) verlangt aber fuer jede Id eine UUIDv7. Deshalb traegt der Export dieselben Bytes mit Version 7 und
    /// RFC-Variante: gleich von Export zu Export. Beim Import zaehlt nur <c>isInbox</c>, nicht die Kennung.
    /// </summary>
    public static Guid ExportInboxId(Guid inboxId)
    {
        var bytes = inboxId.ToByteArray(bigEndian: true);
        bytes[_versionByte] = (byte)(0x70 | (bytes[_versionByte] & 0x0F));
        bytes[_variantByte] = (byte)(0x80 | (bytes[_variantByte] & 0x3F));
        return new Guid(bytes, bigEndian: true);
    }

    /// <summary>Der Eingang wie im Export des Servers: fester Name, ohne Ordner, Farbe und Symbol.</summary>
    public static ExportList Inbox(TodoList inbox) => new(
        ExportInboxId(inbox.Id),
        _inboxName,
        IsInbox: true,
        FolderId: null,
        Color: null,
        Icon: null,
        SortModeOf(inbox.Sort.Value),
        SortOrder: 0,
        inbox.CreatedAt.UtcDateTime,
        UpdatedAt(inbox));

    /// <summary>Fehlt der Eingang in SQLite, steht er trotzdem im Export, damit jede Aufgabe eine Liste hat.</summary>
    public static ExportList Inbox(Guid inboxId, DateTimeOffset at) => new(
        ExportInboxId(inboxId), _inboxName, IsInbox: true, FolderId: null, Color: null, Icon: null, SortModes.Manual, SortOrder: 0,
        at.UtcDateTime, at.UtcDateTime);

    /// <summary>Ein Ordner, der nicht im Export steht (etwa im Papierkorb), wird wie im Server-Export zu "kein Ordner".</summary>
    public static ExportList ToExport(TodoList list, IReadOnlySet<Guid> folderIds) => new(
        list.Id,
        list.Title.Value,
        IsInbox: false,
        list.FolderId.Value is { } folderId && folderIds.Contains(folderId) ? folderId : null,
        SyncAppearance.ColorKey(list.Color.Value),
        SyncAppearance.IconName(list.Icon.Value),
        SortModeOf(list.Sort.Value),
        list.SortOrder.Value,
        list.CreatedAt.UtcDateTime,
        UpdatedAt(list));

    /// <summary>
    /// Aufgaben mit einer Liste, die nicht im Export steht, gehoeren zum Eingang (<paramref name="exportInboxId"/>, die Kennung
    /// des Eingangs im Export); dazu gehoeren auch die Aufgaben des Eingangs selbst.
    /// </summary>
    public static ExportTask ToExport(TodoTask task, IReadOnlySet<Guid> listIds, Guid exportInboxId) => new(
        task.Id,
        listIds.Contains(task.ListId.Value) ? task.ListId.Value : exportInboxId,
        task.Title.Value,
        task.Note.Value.Length == 0 ? null : task.Note.Value,
        SyncJson.FormatDate(task.DueDate.Value),
        SyncJson.FormatTime(task.DueTime.Value),
        SyncJson.FormatMoment(task.ReminderAt.Value),
        task.Completed.Value,
        task.Completed.Value ? task.Completed.UpdatedAt.UtcDateTime : null,
        task.SortOrder.Value,
        task.CreatedAt.UtcDateTime,
        Latest(
            task.CreatedAt, task.ListId.UpdatedAt, task.Title.UpdatedAt, task.Note.UpdatedAt, task.DueDate.UpdatedAt,
            task.DueTime.UpdatedAt, task.ReminderAt.UpdatedAt, task.Completed.UpdatedAt, task.SortOrder.UpdatedAt,
            task.Deleted.UpdatedAt));

    private static string SortModeOf(TaskSort sort) => sort == TaskSort.ByDate ? SortModes.Due : SortModes.Manual;

    private static DateTime UpdatedAt(TodoList list) => Latest(
        list.CreatedAt, list.Title.UpdatedAt, list.SortOrder.UpdatedAt, list.Deleted.UpdatedAt, list.Color.UpdatedAt,
        list.Icon.UpdatedAt, list.FolderId.UpdatedAt, list.Sort.UpdatedAt);

    /// <summary>Wie im Server: <c>updatedAt</c> ist der neueste Zeitstempel aller abgeglichenen Felder.</summary>
    private static DateTime Latest(params DateTimeOffset[] stamps) => stamps.Max().UtcDateTime;
}
