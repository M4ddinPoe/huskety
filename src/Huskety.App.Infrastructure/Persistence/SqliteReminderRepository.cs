using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteReminderRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<Reminder>(connections), IReminderRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "TaskId",
        "TriggerDate", "TriggerTime", "TriggerMinutesBefore", "TriggerUpdatedAt",
        "Deleted", "DeletedUpdatedAt",
    ];

    protected override string Table => "Reminders";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task<IReadOnlyList<Reminder>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var found = await QueryAsync("WHERE TaskId = @TaskId", new SqliteParameter("@TaskId", taskId.ToString()), cancellationToken);
        return found
            .OrderBy(reminder => reminder.Deleted.Value)
            .ThenByDescending(reminder => reminder.Trigger.UpdatedAt)
            .ThenByDescending(reminder => reminder.CreatedAt)
            .ThenBy(reminder => reminder.Id)
            .ToList();
    }

    public async Task<IReadOnlyList<Reminder>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken) =>
        await QueryAsync(
            "WHERE Deleted = 0 AND TaskId IN (SELECT Id FROM TodoTasks WHERE ListId = @ListId AND Deleted = 0)",
            new SqliteParameter("@ListId", listId.ToString()),
            cancellationToken);

    protected override void Bind(SqliteParameters parameters, Reminder entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.Add("TaskId", entity.TaskId);
        parameters.Add("TriggerDate", entity.Trigger.Value.Date);
        parameters.Add("TriggerTime", entity.Trigger.Value.Time);
        parameters.Add("TriggerMinutesBefore", entity.Trigger.Value.MinutesBefore);
        parameters.Add("TriggerUpdatedAt", entity.Trigger.UpdatedAt);
        parameters.AddStamped("Deleted", entity.Deleted);
    }

    protected override Reminder Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("TaskId"),
        new(
            ReminderTrigger.Restore(row.NullableDate("TriggerDate"), row.NullableClock("TriggerTime"), row.NullableInt("TriggerMinutesBefore")),
            row.Time("TriggerUpdatedAt")),
        row.Stamped("Deleted", row.Bool));
}
