using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

internal static class TodoMapper
{
    public static FolderResponse ToResponse(StoredFolder folder) =>
        new(folder.Id, folder.Name.Value, folder.SortOrder.Value, folder.CreatedAt, folder.UpdatedAt);

    public static ListResponse ToResponse(StoredList list) => new(
        list.Id,
        list.Name.Value,
        list.FolderId.Value,
        list.Color.Value,
        list.Icon.Value,
        list.SortOrder.Value,
        list.SortMode.Value,
        list.CreatedAt,
        list.UpdatedAt);

    public static TaskResponse ToResponse(StoredTask task) => new(
        task.Id,
        task.ListId.Value,
        task.Title.Value,
        task.Note.Value,
        Fields.FormatDate(task.DueDate.Value),
        Fields.FormatTime(task.DueTime.Value),
        Fields.FormatReminder(task.ReminderAt.Value),
        task.Completed.Value,
        task.SortOrder.Value,
        task.CreatedAt,
        task.UpdatedAt);
}
