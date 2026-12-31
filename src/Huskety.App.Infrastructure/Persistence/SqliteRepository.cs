using Huskety.App.Application.Abstractions;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Gemeinsame Speicherlogik: Upsert ueber die Kennung, Lesen einzeln und als Liste.</summary>
internal abstract class SqliteRepository<TEntity>(ISqliteConnectionFactory connections) : ISyncRepository<TEntity>
    where TEntity : class
{
    private string? _upsertSql;

    /// <summary>Verbindungsquelle fuer abgeleitete Repositories mit eigenen Abfragen.</summary>
    protected ISqliteConnectionFactory Connections { get; } = connections;

    /// <summary>Tabellenname.</summary>
    protected abstract string Table { get; }

    /// <summary>Alle Spalten; die erste ist die Kennung <c>Id</c>.</summary>
    protected abstract IReadOnlyList<string> Columns { get; }

    protected abstract void Bind(SqliteParameters parameters, TEntity entity);

    protected abstract TEntity Read(SqliteRow row);

    public async Task SaveAsync(TEntity entity, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = _upsertSql ??= BuildUpsertSql();
        Bind(new SqliteParameters(command), entity);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SaveAllAsync(IReadOnlyList<TEntity> entities, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var entity in entities)
        {
            await SaveInAsync(connection, transaction, entity, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    internal async Task SaveInAsync(
        SqliteConnection connection, SqliteTransaction transaction, TEntity entity, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = _upsertSql ??= BuildUpsertSql();
        Bind(new SqliteParameters(command), entity);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var found = await QueryAsync("WHERE Id = @Id", new SqliteParameter("@Id", id.ToString()), cancellationToken);
        return found.FirstOrDefault();
    }

    public async Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken) =>
        await QueryAsync(string.Empty, null, cancellationToken);

    /// <summary>Liest einen Eintrag ueber eine vorhandene Verbindung und Transaktion, damit der Abgleich ohne Luecke lesen und schreiben kann.</summary>
    internal async Task<TEntity?> FindInAsync(
        SqliteConnection connection, SqliteTransaction transaction, Guid id, CancellationToken cancellationToken)
    {
        var found = await QueryOnAsync(
            connection, transaction, "WHERE Id = @Id", new SqliteParameter("@Id", id.ToString()), cancellationToken);
        return found.FirstOrDefault();
    }

    /// <summary>Liest alle Eintraege ueber eine vorhandene Verbindung und Transaktion, etwa fuer einen stimmigen Export mehrerer Tabellen.</summary>
    internal Task<List<TEntity>> ListInAsync(
        SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken) =>
        QueryOnAsync(connection, transaction, string.Empty, null, cancellationToken);

    protected async Task<List<TEntity>> QueryAsync(string where, SqliteParameter? parameter, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        return await QueryOnAsync(connection, null, where, parameter, cancellationToken);
    }

    private async Task<List<TEntity>> QueryOnAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string where,
        SqliteParameter? parameter,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT {string.Join(", ", Columns)} FROM {Table} {where} ORDER BY Id";
        if (parameter is not null)
        {
            command.Parameters.Add(parameter);
        }

        var result = new List<TEntity>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var row = new SqliteRow(reader);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(Read(row));
        }

        return result;
    }

    private string BuildUpsertSql()
    {
        var names = string.Join(", ", Columns);
        var values = string.Join(", ", Columns.Select(column => "@" + column));
        var updates = string.Join(", ", Columns.Skip(1).Select(column => $"{column} = excluded.{column}"));
        return $"INSERT INTO {Table} ({names}) VALUES ({values}) ON CONFLICT(Id) DO UPDATE SET {updates}";
    }
}
