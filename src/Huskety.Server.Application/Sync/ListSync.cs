using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Felder einer Liste im Abgleich.</summary>
internal static class ListSync
{
    public static Prepared<StoredList> Prepare(string field, SyncValue value, DateTimeOffset at, string device) => field switch
    {
        "name" => PreparedChange.When<StoredList>(
            value.TryRequiredText(Fields.NameMax, out var name), list => list.MergeName(name, at, device)),
        "folderId" => PreparedChange.WhenReferencing<StoredList>(
            value.TryId(out var folder), SyncKinds.Folder, folder, list => list.MergeFolder(folder, at, device)),
        "color" => PreparedChange.When<StoredList>(
            value.TryOptionalText(Fields.KeyMax, true, out var color), list => list.MergeColor(color, at, device)),
        "icon" => PreparedChange.When<StoredList>(
            value.TryOptionalText(Fields.KeyMax, true, out var icon), list => list.MergeIcon(icon, at, device)),
        "sortOrder" => PreparedChange.When<StoredList>(value.TryNumber(out var order), list => list.MergeSortOrder(order, at, device)),
        "sortMode" => PrepareSortMode(value, at, device),
        SyncKinds.DeletedField => PreparedChange.When<StoredList>(
            value.TryFlag(out var deleted), list => list.MergeDeleted(deleted, at, device)),
        _ => PreparedChange.UnknownField<StoredList>(),
    };

    public static IEnumerable<PulledChange> Read(StoredList list)
    {
        yield return Pulled.Of(SyncKinds.List, list.Id, "name", list.Name);
        yield return Pulled.Of(SyncKinds.List, list.Id, "folderId", list.FolderId);
        yield return Pulled.Of(SyncKinds.List, list.Id, "color", list.Color);
        yield return Pulled.Of(SyncKinds.List, list.Id, "icon", list.Icon);
        yield return Pulled.Of(SyncKinds.List, list.Id, "sortOrder", list.SortOrder);
        yield return Pulled.Of(SyncKinds.List, list.Id, "sortMode", list.SortMode);
        yield return Pulled.Of(SyncKinds.List, list.Id, SyncKinds.DeletedField, list.Deleted);
    }

    private static Prepared<StoredList> PrepareSortMode(SyncValue value, DateTimeOffset at, string device)
    {
        var valid = value.TryRequiredText(Fields.KeyMax, out var mode) && SortModes.IsKnown(mode);
        return PreparedChange.When<StoredList>(valid, list => list.MergeSortMode(mode, at, device));
    }
}
