using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts.Export;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Export;

/// <summary>
/// Export im lokalen Modus (US-701b): liest Ordner, Listen und Aufgaben in einer Transaktion, damit die Verweise stimmen.
/// Wie beim Server fehlt der Papierkorb: geloeschte und endgueltig entfernte Eintraege sowie Aufgaben geloeschter Listen.
/// </summary>
internal sealed class LocalExportSource(ISqliteConnectionFactory connections) : ILocalExportSource
{
    private static readonly Guid _inboxId = TodoList.InboxIdFor(LocalUser.Id);

    private readonly SqliteFolderRepository _folders = new(connections);
    private readonly SqliteTodoListRepository _lists = new(connections);
    private readonly SqliteTaskRepository _tasks = new(connections);

    public async Task<HusketyExport> ReadAsync(DateTimeOffset exportedAt, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var folders = await _folders.ListInAsync(connection, transaction, cancellationToken);
        var lists = await _lists.ListInAsync(connection, transaction, cancellationToken);
        var tasks = await _tasks.ListInAsync(connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Build(exportedAt, folders, lists, tasks);
    }

    private static HusketyExport Build(
        DateTimeOffset exportedAt, List<Folder> folders, List<TodoList> lists, List<TodoTask> tasks)
    {
        var aliveFolders = folders.Where(folder => !folder.Deleted.Value).ToList();
        var folderIds = aliveFolders.Select(folder => folder.Id).ToHashSet();
        var inbox = lists.FirstOrDefault(list => list.Id == _inboxId);
        var exportLists = new List<ExportList>
        {
            inbox is null ? LocalExportMapper.Inbox(_inboxId, exportedAt) : LocalExportMapper.Inbox(inbox),
        };
        exportLists.AddRange(lists
            .Where(list => list.Id != _inboxId && !list.Deleted.Value)
            .Select(list => LocalExportMapper.ToExport(list, folderIds)));

        // Der Eingang laesst sich nicht loeschen; seine Aufgaben gehoeren nie zum Papierkorb einer Liste.
        var deletedListIds = lists.Where(list => list.Id != _inboxId && list.Deleted.Value).Select(list => list.Id).ToHashSet();
        var listIds = exportLists.Select(list => list.Id).ToHashSet();
        var exportTasks = tasks
            .Where(task => !task.Deleted.Value && !deletedListIds.Contains(task.ListId.Value))
            .Select(task => LocalExportMapper.ToExport(task, listIds, exportLists[0].Id))
            .ToList();
        return new HusketyExport(
            ExportFormat.Name,
            ExportFormat.Version,
            exportedAt.UtcDateTime,
            [.. aliveFolders.Select(LocalExportMapper.ToExport)],
            exportLists,
            exportTasks);
    }
}
