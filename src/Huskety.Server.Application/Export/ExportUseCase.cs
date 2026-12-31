using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Export;

internal sealed class ExportUseCase(
    IFolderStore folders,
    IListStore lists,
    ITaskStore tasks,
    IUserRepository users,
    IReadSnapshot snapshot,
    HusketySettings settings,
    TimeProvider time) : IExportUseCase
{
    public async Task<TodoResult<ExportFile>> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await users.FindByIdAsync(userId, cancellationToken) is not { } user)
        {
            return TodoResults.NotFound<ExportFile>();
        }

        var now = time.StorageNow();
        var export = Build(user.Id, user.CreatedAt, now, await ReadAsync(userId, cancellationToken));
        var zone = TimeZones.Effective(user.TimeZone, settings.DefaultTimeZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return TodoResults.Ok(new ExportFile(ExportFormat.FileName(today), export));
    }

    /// <summary>Ein Stand fuer alle drei Abfragen: Verweise von Aufgaben auf Listen und von Listen auf Ordner bleiben stimmig.</summary>
    private Task<(IReadOnlyList<StoredFolder> Folders, IReadOnlyList<StoredList> Lists, IReadOnlyList<StoredTask> Tasks)> ReadAsync(
        Guid userId, CancellationToken cancellationToken) =>
        snapshot.RunAsync(
            async () => (
                await folders.AllAsync(userId, cancellationToken),
                await lists.AllAsync(userId, cancellationToken),
                await tasks.AllAsync(userId, cancellationToken)),
            cancellationToken);

    private static HusketyExport Build(
        Guid userId,
        DateTimeOffset createdAt,
        DateTimeOffset now,
        (IReadOnlyList<StoredFolder> Folders, IReadOnlyList<StoredList> Lists, IReadOnlyList<StoredTask> Tasks) stored)
    {
        var inboxId = ExportInbox.IdFor(userId, createdAt);
        var folderIds = stored.Folders.Select(folder => folder.Id).ToHashSet();
        var listIds = stored.Lists.Select(list => list.Id).ToHashSet();
        var exportLists = new List<ExportList> { ExportMapper.Inbox(inboxId, createdAt) };
        exportLists.AddRange(stored.Lists.Select(list => ExportMapper.ToExport(list, folderIds)));
        return new HusketyExport(
            ExportFormat.Name,
            ExportFormat.Version,
            now.UtcDateTime,
            [.. stored.Folders.Select(ExportMapper.ToExport)],
            exportLists,
            [.. stored.Tasks.Select(task => ExportMapper.ToExport(task, listIds, inboxId))]);
    }
}
