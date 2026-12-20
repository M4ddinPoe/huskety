using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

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
