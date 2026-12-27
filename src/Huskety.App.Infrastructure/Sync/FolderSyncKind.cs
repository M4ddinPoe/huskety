using System.Text.Json;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

internal sealed class FolderSyncKind(SqliteRepository<Folder> repository) : SyncKind<Folder>(repository)
{
    public override string Kind => SyncKinds.Folder;

    protected override bool IsInbox(Folder entity) => false;

    protected override bool IsPurged(Folder entity) => false;

    protected override Folder Create(Guid id, DateTimeOffset at) =>
        new(id, at, new(string.Empty, Never), new(0, Never), new(false, at), new(false, Never));

    protected override Folder Apply(Folder folder, string field, JsonElement value, Stamp stamp) => field switch
    {
        "name" when SyncJson.TryString(value, out var name) => folder with { Title = stamp.Merge(folder.Title, name) },
        "sortOrder" when SyncJson.TryLong(value, out var order) => folder with { SortOrder = stamp.Merge(folder.SortOrder, order) },
        SyncKinds.DeletedField when SyncJson.TryBool(value, out var deleted) =>
            folder with { Deleted = stamp.Merge(folder.Deleted, deleted) },
        _ => folder,
    };

    protected override Folder Purge(Folder folder, Stamp stamp) =>
        folder with { Deleted = stamp.Merge(folder.Deleted, true) };

    protected override IEnumerable<(string Field, JsonElement Value, DateTimeOffset At)> Read(Folder folder)
    {
        yield return ("name", SyncJson.Of(folder.Title.Value), folder.Title.UpdatedAt);
        yield return ("sortOrder", SyncJson.Of(folder.SortOrder.Value), folder.SortOrder.UpdatedAt);
        yield return (SyncKinds.DeletedField, SyncJson.Of(folder.Deleted.Value), folder.Deleted.UpdatedAt);
    }
}
