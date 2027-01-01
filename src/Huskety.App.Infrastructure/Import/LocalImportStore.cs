using System.Data;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Import;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts.Export;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Import;

/// <summary>
/// Import im lokalen Modus (US-702c): Lesen des Bestands und Anlegen in einer Transaktion, ueber dieselben Repositories wie jedes
/// andere Speichern. Die Ausloeser des Abgleichs merken jedes angelegte Feld vor, so gehen die Daten beim Uebernehmen ins Konto
/// (US-409) mit. Die Transaktion sperrt sofort (<c>BEGIN IMMEDIATE</c>), damit zwischen Lesen und Schreiben nichts dazukommt.
/// </summary>
internal sealed class LocalImportStore(ISqliteConnectionFactory connections) : ILocalImportStore
{
    /// <summary>Die Ids der Datei als ein JSON-Parameter: ein Befehl je Abfrage, egal wie gross die Datei ist.</summary>
    private const string _inFile = "Id IN (SELECT value FROM json_each(@Ids))";

    private const string _inFileEntity = "EntityId IN (SELECT value FROM json_each(@Ids))";

    /// <summary>
    /// Vergeben ist eine Id auch, wenn nur noch eine Vormerkung oder die endgueltige Ablehnung <c>purged</c> des Abgleichs von ihr
    /// uebrig ist. Andere Ablehnungen (z. B. <c>validation</c>) hinterlassen keinen Eintrag und vergeben die Id nicht.
    /// </summary>
    private const string _takenSql =
        $"SELECT Id FROM Folders WHERE {_inFile} UNION SELECT Id FROM TodoLists WHERE {_inFile} UNION SELECT Id FROM TodoTasks WHERE {_inFile} "
        + $"UNION SELECT EntityId FROM sync_pending WHERE {_inFileEntity} "
        + $"UNION SELECT EntityId FROM sync_rejected WHERE Reason = 'purged' AND {_inFileEntity}";

    private const string _aliveFoldersSql = $"SELECT Id FROM Folders WHERE Deleted = 0 AND {_inFile}";
    private const string _aliveListsSql = $"SELECT Id FROM TodoLists WHERE Deleted = 0 AND {_inFile}";

    private readonly SqliteFolderRepository _folders = new(connections);
    private readonly SqliteTodoListRepository _lists = new(connections);
    private readonly SqliteTaskRepository _tasks = new(connections);

    public async Task<ImportResponse> ImportAsync(
        IReadOnlyCollection<Guid> ids,
        Func<LocalImportTargets, LocalImportPlan> plan,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var fileIds = JsonSerializer.Serialize(ids.Select(id => id.ToString()));
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction(IsolationLevel.Serializable, deferred: false);
        var targets = new LocalImportTargets(
            await IdsAsync(connection, transaction, _takenSql, fileIds, cancellationToken),
            await IdsAsync(connection, transaction, _aliveFoldersSql, fileIds, cancellationToken),
            await IdsAsync(connection, transaction, _aliveListsSql, fileIds, cancellationToken));
        var built = plan(targets);
        foreach (var folder in built.Folders)
        {
            await _folders.SaveInAsync(connection, transaction, LocalImportMapper.ToFolder(folder, now), cancellationToken);
        }

        foreach (var list in built.Lists)
        {
            await _lists.SaveInAsync(connection, transaction, LocalImportMapper.ToList(list, now), cancellationToken);
        }

        foreach (var task in built.Tasks)
        {
            await _tasks.SaveInAsync(connection, transaction, LocalImportMapper.ToTask(task, now), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return built.Counts;
    }

    private static async Task<HashSet<Guid>> IdsAsync(
        SqliteConnection connection, SqliteTransaction transaction, string sql, string fileIds, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Ids", fileIds);
        var ids = new HashSet<Guid>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            ids.Add(Guid.Parse(reader.GetString(0)));
        }

        return ids;
    }
}
