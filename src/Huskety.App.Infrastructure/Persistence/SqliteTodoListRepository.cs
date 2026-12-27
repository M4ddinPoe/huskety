using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteTodoListRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<TodoList>(connections), ITodoListRepository
{
    private readonly ISqliteConnectionFactory _connections = connections;
    private readonly SqliteTaskRepository _tasks = new(connections);

    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "Title", "TitleUpdatedAt", "TitleDeviceId", "SortOrder", "SortOrderUpdatedAt", "SortOrderDeviceId",
        "Deleted", "DeletedUpdatedAt", "DeletedDeviceId",
        "Color", "ColorUpdatedAt", "ColorDeviceId", "Icon", "IconUpdatedAt", "IconDeviceId",
        "FolderId", "FolderIdUpdatedAt", "FolderIdDeviceId", "Sort", "SortUpdatedAt", "SortDeviceId",
        "CompletedExpanded", "CompletedExpandedUpdatedAt",
    ];

    protected override string Table => "TodoLists";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task SaveWithTasksAsync(TodoList list, IReadOnlyList<TodoTask> tasks, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var task in tasks)
        {
            await _tasks.SaveInAsync(connection, transaction, task, cancellationToken);
        }

        await SaveInAsync(connection, transaction, list, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    protected override void Bind(SqliteParameters parameters, TodoList entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.AddStamped("Title", entity.Title);
        parameters.AddStamped("SortOrder", entity.SortOrder);
        parameters.AddStamped("Deleted", entity.Deleted);
        parameters.AddStamped("Color", entity.Color);
        parameters.AddStamped("Icon", entity.Icon);
        parameters.AddStamped("FolderId", entity.FolderId);
        parameters.AddStamped("Sort", entity.Sort);
        parameters.AddStampedLocal("CompletedExpanded", entity.CompletedExpanded);
    }

    protected override TodoList Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Stamped("Title", row.String),
        row.Stamped("SortOrder", row.Long),
        row.Stamped("Deleted", row.Bool),
        row.Stamped("Color", row.String),
        row.Stamped("Icon", row.String),
        row.Stamped("FolderId", row.NullableGuid),
        row.Stamped("Sort", row.Enum<TaskSort>),
        row.StampedLocal("CompletedExpanded", row.Bool));
}
