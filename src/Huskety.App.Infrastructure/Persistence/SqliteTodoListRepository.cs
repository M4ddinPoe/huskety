using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteTodoListRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<TodoList>(connections), ITodoListRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "Title", "TitleUpdatedAt", "SortOrder", "SortOrderUpdatedAt", "Deleted", "DeletedUpdatedAt",
        "Color", "ColorUpdatedAt", "Icon", "IconUpdatedAt",
    ];

    protected override string Table => "TodoLists";

    protected override IReadOnlyList<string> Columns => _columns;

    protected override void Bind(SqliteParameters parameters, TodoList entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.AddStamped("Title", entity.Title);
        parameters.AddStamped("SortOrder", entity.SortOrder);
        parameters.AddStamped("Deleted", entity.Deleted);
        parameters.AddStamped("Color", entity.Color);
        parameters.AddStamped("Icon", entity.Icon);
    }

    protected override TodoList Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Stamped("Title", row.String),
        row.Stamped("SortOrder", row.Long),
        row.Stamped("Deleted", row.Bool),
        row.Stamped("Color", row.String),
        row.Stamped("Icon", row.String));
}
