using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteTaskRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<TodoTask>(connections), ITaskRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "ListId", "ListIdUpdatedAt", "ListIdDeviceId",
        "Title", "TitleUpdatedAt", "TitleDeviceId",
        "DueDate", "DueDateUpdatedAt", "DueDateDeviceId",
        "DueTime", "DueTimeUpdatedAt", "DueTimeDeviceId",
        "Completed", "CompletedUpdatedAt", "CompletedDeviceId",
        "RepeatInterval", "RepeatUnit", "RepeatWeekdays", "RepeatEndsAt", "RepeatUpdatedAt",
        "SortOrder", "SortOrderUpdatedAt", "SortOrderDeviceId",
        "Deleted", "DeletedUpdatedAt", "DeletedDeviceId",
        "Note", "NoteUpdatedAt", "NoteDeviceId",
        "ReminderAt", "ReminderAtUpdatedAt", "ReminderAtDeviceId",
    ];

    protected override string Table => "TodoTasks";

    protected override IReadOnlyList<string> Columns => _columns;

    public async Task<IReadOnlyDictionary<Guid, int>> CountActiveByListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT ListId, COUNT(*) FROM TodoTasks WHERE Deleted = 0 GROUP BY ListId";
        var counts = new Dictionary<Guid, int>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            counts[Guid.Parse(reader.GetString(0))] = reader.GetInt32(1);
        }

        return counts;
    }

    public async Task<long?> GetMaxSortOrderAsync(Guid listId, CancellationToken cancellationToken)
    {
        await using var connection = await Connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT MAX(SortOrder) FROM TodoTasks WHERE ListId = @ListId AND Deleted = 0";
        command.Parameters.AddWithValue("@ListId", listId.ToString());
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null or DBNull ? null : Convert.ToInt64(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<TodoTask>> ListDeletedAsync(CancellationToken cancellationToken) =>
        await QueryAsync("WHERE Deleted = 1 AND Title <> ''", null, cancellationToken);

    public async Task<IReadOnlyList<TodoTask>> ListByListAsync(Guid listId, CancellationToken cancellationToken) =>
        await QueryAsync("WHERE ListId = @ListId", new SqliteParameter("@ListId", listId.ToString()), cancellationToken);

    public async Task<IReadOnlyList<TodoTask>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken) =>
        await QueryAsync(
            "WHERE ListId = @ListId AND Deleted = 0", new SqliteParameter("@ListId", listId.ToString()), cancellationToken);

    public async Task<IReadOnlyList<TodoTask>> ListOpenDueUntilAsync(DateOnly day, CancellationToken cancellationToken) =>
        await QueryAsync(
            "WHERE Deleted = 0 AND Completed = 0 AND DueDate IS NOT NULL AND DueDate <= @Day",
            new SqliteParameter("@Day", day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
            cancellationToken);

    public async Task<IReadOnlyList<TodoTask>> ListOpenWithReminderAsync(CancellationToken cancellationToken) =>
        await QueryAsync("WHERE Deleted = 0 AND Completed = 0 AND ReminderAt IS NOT NULL", null, cancellationToken);

    protected override void Bind(SqliteParameters parameters, TodoTask entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.AddStamped("ListId", entity.ListId);
        parameters.AddStamped("Title", entity.Title);
        parameters.AddStamped("DueDate", entity.DueDate);
        parameters.AddStamped("DueTime", entity.DueTime);
        parameters.AddStamped("Completed", entity.Completed);
        BindRepeat(parameters, entity.Repeat);
        parameters.AddStamped("SortOrder", entity.SortOrder);
        parameters.AddStamped("Deleted", entity.Deleted);
        parameters.AddStamped("Note", entity.Note);
        parameters.AddStamped("ReminderAt", entity.ReminderAt);
    }

    protected override TodoTask Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Stamped("ListId", row.Guid),
        row.Stamped("Title", row.String),
        row.Stamped("DueDate", row.NullableDate),
        row.Stamped("DueTime", row.NullableClock),
        row.Stamped("Completed", row.Bool),
        ReadRepeat(row),
        row.Stamped("SortOrder", row.Long),
        row.Stamped("Deleted", row.Bool),
        row.Stamped("Note", row.String),
        row.Stamped("ReminderAt", row.NullableMoment));

    private static void BindRepeat(SqliteParameters parameters, Stamped<Recurrence> repeat)
    {
        parameters.Add("RepeatInterval", repeat.Value.Interval);
        parameters.Add("RepeatUnit", repeat.Value.Unit);
        parameters.Add("RepeatWeekdays", repeat.Value.Weekdays);
        parameters.Add("RepeatEndsAt", repeat.Value.EndsAt);
        parameters.Add("RepeatUpdatedAt", repeat.UpdatedAt);
    }

    private static Stamped<Recurrence> ReadRepeat(SqliteRow row) => new(
        new Recurrence(
            row.Int("RepeatInterval"),
            row.Enum<RecurrenceUnit>("RepeatUnit"),
            row.Int("RepeatWeekdays"),
            row.NullableTime("RepeatEndsAt")),
        row.Time("RepeatUpdatedAt"));
}
