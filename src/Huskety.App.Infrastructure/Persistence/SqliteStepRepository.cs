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
        parameters.AddStampedLocal("Title", entity.Title);
        parameters.AddStampedLocal("Completed", entity.Completed);
        parameters.AddStampedLocal("SortOrder", entity.SortOrder);
        parameters.AddStampedLocal("Deleted", entity.Deleted);
    }

    protected override TaskStep Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("TaskId"),
        row.StampedLocal("Title", row.String),
        row.StampedLocal("Completed", row.Bool),
        row.StampedLocal("SortOrder", row.Long),
        row.StampedLocal("Deleted", row.Bool));
}
