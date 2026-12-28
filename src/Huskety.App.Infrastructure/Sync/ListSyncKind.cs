using System.Text.Json;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

internal sealed class ListSyncKind(SqliteRepository<TodoList> repository) : SyncKind<TodoList>(repository)
{
    public override string Kind => SyncKinds.List;

    protected override bool IsInbox(TodoList entity) => entity.IsInbox;

    protected override bool IsPurged(TodoList entity) => entity.IsPurged;

    protected override TodoList Create(Guid id, DateTimeOffset at) => new(
        id, at, new(string.Empty, Never), new(0, Never), new(false, Never), new(TodoList.DefaultColor, Never),
        new(TodoList.DefaultIcon, Never), new(null, Never), new(TaskSort.Manual, Never), new(false, at));

    protected override TodoList Apply(TodoList list, string field, JsonElement value, Stamp stamp) => field switch
    {
        "name" when SyncJson.TryString(value, out var name) => list with { Title = stamp.Merge(list.Title, name) },
        "sortOrder" when SyncJson.TryLong(value, out var order) => list with { SortOrder = stamp.Merge(list.SortOrder, order) },
        "color" when SyncJson.TryOptionalString(value, out var color) =>
            list with { Color = stamp.Merge(list.Color, SyncAppearance.ColorHex(color)) },
        "icon" when SyncJson.TryOptionalString(value, out var icon) =>
            list with { Icon = stamp.Merge(list.Icon, SyncAppearance.IconFromName(icon)) },
        "folderId" when SyncJson.TryOptionalId(value, out var folder) => list with { FolderId = stamp.Merge(list.FolderId, folder) },
        "sortMode" when SyncJson.TryString(value, out var mode) && SortModes.IsKnown(mode) =>
            list with { Sort = stamp.Merge(list.Sort, mode == SortModes.Due ? TaskSort.ByDate : TaskSort.Manual) },
        SyncKinds.DeletedField when SyncJson.TryBool(value, out var deleted) =>
            list with { Deleted = stamp.Merge(list.Deleted, deleted) },
        _ => list,
    };

    protected override TodoList Purge(TodoList list, Stamp stamp) =>
        list with { Title = new(string.Empty, stamp.At, stamp.Device), Deleted = stamp.Merge(list.Deleted, true) };

    protected override IEnumerable<(string Field, JsonElement Value, DateTimeOffset At)> Read(TodoList list)
    {
        yield return ("name", SyncJson.Of(list.Title.Value), list.Title.UpdatedAt);
        yield return ("sortOrder", SyncJson.Of(list.SortOrder.Value), list.SortOrder.UpdatedAt);
        yield return ("color", SyncJson.Of(SyncAppearance.ColorKey(list.Color.Value)), list.Color.UpdatedAt);
        yield return ("icon", SyncJson.Of(SyncAppearance.IconName(list.Icon.Value)), list.Icon.UpdatedAt);
        yield return ("folderId", SyncJson.OfId(list.FolderId.Value), list.FolderId.UpdatedAt);
        yield return ("sortMode", SyncJson.Of(list.Sort.Value == TaskSort.ByDate ? SortModes.Due : SortModes.Manual), list.Sort.UpdatedAt);
        yield return (SyncKinds.DeletedField, SyncJson.Of(list.Deleted.Value), list.Deleted.UpdatedAt);
    }
}
