using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteFolderRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<Folder>(connections), IFolderRepository
{
    private readonly ISqliteConnectionFactory _connections = connections;
    private readonly SqliteTodoListRepository _lists = new(connections);

    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "Title", "TitleUpdatedAt", "TitleDeviceId", "SortOrder", "SortOrderUpdatedAt", "SortOrderDeviceId",
        "Collapsed", "CollapsedUpdatedAt", "CollapsedDeviceId", "Deleted", "DeletedUpdatedAt", "DeletedDeviceId",
    ];

    protected override string Table => "Folders";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task SaveWithListsAsync(Folder folder, IReadOnlyList<TodoList> lists, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var list in lists)
        {
            await _lists.SaveInAsync(connection, transaction, list, cancellationToken);
        }

        await SaveInAsync(connection, transaction, folder, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    protected override void Bind(SqliteParameters parameters, Folder entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.AddStamped("Title", entity.Title);
        parameters.AddStamped("SortOrder", entity.SortOrder);
        parameters.AddStamped("Collapsed", entity.Collapsed);
        parameters.AddStamped("Deleted", entity.Deleted);
    }

    protected override Folder Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Stamped("Title", row.String),
        row.Stamped("SortOrder", row.Long),
        row.Stamped("Collapsed", row.Bool),
        row.Stamped("Deleted", row.Bool));
}
