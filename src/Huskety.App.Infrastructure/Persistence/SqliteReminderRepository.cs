using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteReminderRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<Reminder>(connections), IReminderRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "TaskId", "RemindAt", "RemindAtUpdatedAt", "Deleted", "DeletedUpdatedAt",
    ];

    protected override string Table => "Reminders";

    protected override IReadOnlyList<string> Columns => _columns;

    protected override void Bind(SqliteParameters parameters, Reminder entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.Add("TaskId", entity.TaskId);
        parameters.AddStamped("RemindAt", entity.RemindAt);
        parameters.AddStamped("Deleted", entity.Deleted);
    }

    protected override Reminder Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("TaskId"),
        row.Stamped("RemindAt", row.Time),
        row.Stamped("Deleted", row.Bool));
}
