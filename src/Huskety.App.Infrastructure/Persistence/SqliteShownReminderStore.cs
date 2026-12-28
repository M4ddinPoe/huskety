using System.Globalization;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Gemeldete Erinnerungen in <c>shown_reminders</c> (siehe <see cref="ShownRemindersScript"/>).</summary>
internal sealed class SqliteShownReminderStore(ISqliteConnectionFactory connections) : IShownReminderStore
{
    public async Task<IReadOnlySet<ShownReminder>> FindAsync(
        IReadOnlyCollection<ShownReminder> reminders, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reminders);
        if (reminders.Count == 0)
        {
            return new HashSet<ShownReminder>();
        }

        var taskIds = reminders.Select(reminder => reminder.TaskId).Distinct().ToList();
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var names = taskIds.Select((_, index) => "@T" + index.ToString(CultureInfo.InvariantCulture)).ToList();
        command.CommandText = $"SELECT TaskId, LocalAt FROM shown_reminders WHERE TaskId IN ({string.Join(", ", names)})";
        for (var index = 0; index < taskIds.Count; index++)
        {
            command.Parameters.AddWithValue(names[index], taskIds[index].ToString("D"));
        }

        var stored = new HashSet<(string TaskId, string LocalAt)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            stored.Add((reader.GetString(0), reader.GetString(1)));
        }

        return reminders.Where(reminder => stored.Contains(Key(reminder))).ToHashSet();
    }

    public async Task AddAsync(IReadOnlyCollection<ShownReminder> reminders, DateTimeOffset shownAt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reminders);
        if (reminders.Count == 0)
        {
            return;
        }

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO shown_reminders (TaskId, LocalAt, ShownAt) VALUES (@TaskId, @LocalAt, @ShownAt)
            ON CONFLICT (TaskId, LocalAt) DO UPDATE SET ShownAt = excluded.ShownAt
            """;
        var taskId = command.Parameters.Add("@TaskId", SqliteType.Text);
        var localAt = command.Parameters.Add("@LocalAt", SqliteType.Text);
        command.Parameters.AddWithValue("@ShownAt", shownAt.UtcTicks);
        foreach (var reminder in reminders)
        {
            (taskId.Value, localAt.Value) = Key(reminder);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RemoveShownBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM shown_reminders WHERE ShownAt < @Cutoff";
        command.Parameters.AddWithValue("@Cutoff", cutoff.UtcTicks);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static (string TaskId, string LocalAt) Key(ShownReminder reminder) =>
        (reminder.TaskId.ToString("D"), reminder.LocalAt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
}
