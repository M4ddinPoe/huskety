using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteStepRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<TaskStep>(connections), IStepRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "TaskId",
        "Title", "TitleUpdatedAt",
        "Completed", "CompletedUpdatedAt",
        "SortOrder", "SortOrderUpdatedAt",
        "Deleted", "DeletedUpdatedAt",
    ];

    protected override string Table => "Steps";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task<IReadOnlyList<TaskStep>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken) =>
        await QueryAsync("WHERE TaskId = @TaskId", new SqliteParameter("@TaskId", taskId.ToString()), cancellationToken);

    protected override void Bind(SqliteParameters parameters, TaskStep entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.Add("TaskId", entity.TaskId);
        parameters.AddStamped("Title", entity.Title);
        parameters.AddStamped("Completed", entity.Completed);
        parameters.AddStamped("SortOrder", entity.SortOrder);
        parameters.AddStamped("Deleted", entity.Deleted);
    }

    protected override TaskStep Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("TaskId"),
        row.Stamped("Title", row.String),
        row.Stamped("Completed", row.Bool),
        row.Stamped("SortOrder", row.Long),
        row.Stamped("Deleted", row.Bool));
}
