using Huskety.Contracts.Export;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Export;

internal sealed class ExportUseCase(
    IFolderStore folders,
    IListStore lists,
    ITaskStore tasks,
    IUserRepository users,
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
        var storedFolders = await folders.AllAsync(userId, cancellationToken);
        var storedLists = await lists.AllAsync(userId, cancellationToken);
        var storedTasks = await tasks.AllAsync(userId, cancellationToken);

        var folderIds = storedFolders.Select(folder => folder.Id).ToHashSet();
        var listIds = storedLists.Select(list => list.Id).ToHashSet();
        var exportLists = new List<ExportList> { ExportMapper.Inbox(user.CreatedAt) };
        exportLists.AddRange(storedLists.Select(list => ExportMapper.ToExport(list, folderIds)));

        var export = new HusketyExport(
            ExportFormat.Name,
            ExportFormat.Version,
            now.UtcDateTime,
            [.. storedFolders.Select(ExportMapper.ToExport)],
            exportLists,
            [.. storedTasks.Select(task => ExportMapper.ToExport(task, listIds))]);
        var zone = TimeZones.Effective(user.TimeZone, settings.DefaultTimeZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return TodoResults.Ok(new ExportFile(ExportFormat.FileName(today), export));
    }
}
