using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Felder eines Ordners im Abgleich.</summary>
internal static class FolderSync
{
    public static Prepared<StoredFolder> Prepare(string field, SyncValue value, DateTimeOffset at, string device) => field switch
    {
        "name" => PreparedChange.When<StoredFolder>(
            value.TryRequiredText(Fields.NameMax, out var name), folder => folder.MergeName(name, at, device)),
        "sortOrder" => PreparedChange.When<StoredFolder>(
            value.TryNumber(out var order), folder => folder.MergeSortOrder(order, at, device)),
        SyncKinds.DeletedField => PreparedChange.When<StoredFolder>(
            value.TryFlag(out var deleted), folder => folder.MergeDeleted(deleted, at, device)),
        _ => PreparedChange.UnknownField<StoredFolder>(),
    };

    public static IEnumerable<PulledChange> Read(StoredFolder folder)
    {
        yield return Pulled.Of(SyncKinds.Folder, folder.Id, "name", folder.Name);
        yield return Pulled.Of(SyncKinds.Folder, folder.Id, "sortOrder", folder.SortOrder);
        yield return Pulled.Of(SyncKinds.Folder, folder.Id, SyncKinds.DeletedField, folder.Deleted);
    }
}
