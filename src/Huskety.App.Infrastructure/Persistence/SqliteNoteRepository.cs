using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteNoteRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<Note>(connections), INoteRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "TaskId", "Text", "TextUpdatedAt", "Deleted", "DeletedUpdatedAt",
    ];

    protected override string Table => "Notes";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task<Note?> FindByTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var all = await ListByTaskAsync(taskId, cancellationToken);
        return all.Count > 0 ? all[0] : null;
    }

    public async Task<IReadOnlyList<Note>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var found = await QueryAsync("WHERE TaskId = @TaskId", new SqliteParameter("@TaskId", taskId.ToString()), cancellationToken);
        return found
            .OrderBy(note => note.Deleted.Value)
            .ThenByDescending(note => note.Text.UpdatedAt)
            .ThenByDescending(note => note.CreatedAt)
            .ThenBy(note => note.Id)
            .ToList();
    }

    public async Task<IReadOnlySet<Guid>> ListTaskIdsWithNoteAsync(Guid listId, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT n.TaskId FROM Notes n
            JOIN TodoTasks t ON t.Id = n.TaskId
            WHERE n.Deleted = 0 AND t.ListId = @ListId
            """;
        command.Parameters.AddWithValue("@ListId", listId.ToString());
        return await ReadIdsAsync(command, cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> ListOpenDueTaskIdsWithNoteAsync(DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT n.TaskId FROM Notes n
            JOIN TodoTasks t ON t.Id = n.TaskId
            WHERE n.Deleted = 0 AND t.Deleted = 0 AND t.Completed = 0
              AND t.DueDate IS NOT NULL AND t.DueDate <= @Day
            """;
        command.Parameters.AddWithValue("@Day", day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        return await ReadIdsAsync(command, cancellationToken);
    }

    private static async Task<IReadOnlySet<Guid>> ReadIdsAsync(SqliteCommand command, CancellationToken cancellationToken)
    {
        var ids = new HashSet<Guid>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            ids.Add(Guid.Parse(reader.GetString(0)));
        }

        return ids;
    }

    protected override void Bind(SqliteParameters parameters, Note entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.Add("TaskId", entity.TaskId);
        parameters.AddStamped("Text", entity.Text);
        parameters.AddStamped("Deleted", entity.Deleted);
    }

    protected override Note Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("TaskId"),
        row.Stamped("Text", row.String),
        row.Stamped("Deleted", row.Bool));
}
