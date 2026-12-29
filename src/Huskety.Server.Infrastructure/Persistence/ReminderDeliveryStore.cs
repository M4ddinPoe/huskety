using Huskety.Domain.Reminders;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Reminders;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Jeder Schritt ist ein einzelner SQL-Befehl, damit mehrere Instanzen gleichzeitig laufen koennen: Anlegen ueber den
/// Primaerschluessel mit <c>ON CONFLICT DO NOTHING</c>, Uebernehmen mit <c>FOR UPDATE SKIP LOCKED</c>.
/// </summary>
internal sealed class ReminderDeliveryStore(HusketyDbContext db) : IReminderDeliveryStore
{
    private const string _pending = nameof(ReminderDeliveryStatus.Pending);
    private const string _sent = nameof(ReminderDeliveryStatus.Sent);
    private const string _failed = nameof(ReminderDeliveryStatus.Failed);

    public async Task<IReadOnlyList<ReminderCandidate>> FindCandidatesAsync(
        DateTime earliest, DateTime latest, bool hasDefaultServer, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<ReminderCandidateRow>(
            $"""
            SELECT t.id AS "TaskId", t.reminder_at_value AS "ReminderAt", u."TimeZone" AS "TimeZone"
            FROM tasks AS t
            JOIN users AS u ON u."Id" = t.owner_id
            JOIN ntfy_settings AS n ON n.user_id = t.owner_id
            LEFT JOIN lists AS l ON l.id = t.list_id_value
            WHERE t.reminder_at_value BETWEEN {Local(earliest)} AND {Local(latest)}
              AND NOT t.completed_value AND NOT t.deleted_value AND (l.id IS NULL OR NOT l.deleted_value)
              AND u."LockedAt" IS NULL
              AND (n.server_url IS NOT NULL OR {hasDefaultServer})
              AND NOT EXISTS (SELECT 1 FROM reminder_deliveries AS d
                              WHERE d.task_id = t.id AND d.reminder_at = t.reminder_at_value)
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new ReminderCandidate(new ReminderKey(row.TaskId, row.ReminderAt), row.TimeZone))];
    }

    public Task AddAsync(IReadOnlyList<ReminderKey> keys, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO reminder_deliveries (task_id, reminder_at, status, attempts, next_attempt_at, created_at)
            SELECT k.task_id, k.reminder_at, {_pending}, 0, {now}, {now}
            FROM unnest({TaskIds(keys)}::uuid[], {Times(keys)}::timestamp without time zone[]) AS k(task_id, reminder_at)
            ON CONFLICT (task_id, reminder_at) DO NOTHING
            """,
            cancellationToken);

    public async Task<IReadOnlyList<ClaimedReminder>> ClaimAsync(
        DateTimeOffset now, IReadOnlyList<TimeSpan> retryDelays, int limit, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<ClaimedReminderRow>(
            $"""
            WITH claimed AS (
                SELECT task_id, reminder_at FROM reminder_deliveries
                WHERE status = {_pending} AND next_attempt_at <= {now} AND attempts < {retryDelays.Count}
                ORDER BY next_attempt_at
                LIMIT {limit}
                FOR UPDATE SKIP LOCKED
            ), updated AS (
                UPDATE reminder_deliveries AS d
                SET attempts = d.attempts + 1, next_attempt_at = {now} + ({retryDelays.ToArray()}::interval[])[d.attempts + 1]
                FROM claimed AS c
                WHERE d.task_id = c.task_id AND d.reminder_at = c.reminder_at
                RETURNING d.task_id, d.reminder_at, d.attempts
            )
            SELECT up.task_id AS "TaskId", up.reminder_at AS "ReminderAt", up.attempts AS "Attempts",
                   t.owner_id AS "OwnerId", t.title_value AS "Title", t.reminder_at_value AS "CurrentReminderAt",
                   (NOT t.completed_value AND NOT t.deleted_value AND NOT COALESCE(l.deleted_value, FALSE)
                       AND u."LockedAt" IS NULL) AS "Open",
                   u."TimeZone" AS "TimeZone", n.topic AS "Topic", n.server_url AS "ServerUrl",
                   n.protected_token AS "ProtectedToken", COALESCE(n.hide_title, FALSE) AS "HideTitle"
            FROM updated AS up
            JOIN tasks AS t ON t.id = up.task_id
            JOIN users AS u ON u."Id" = t.owner_id
            LEFT JOIN lists AS l ON l.id = t.list_id_value
            LEFT JOIN ntfy_settings AS n ON n.user_id = t.owner_id
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => row.ToClaimed())];
    }

    public async Task FinishAsync(IReadOnlyList<ReminderOutcome> outcomes, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (outcomes.All(outcome => outcome.Result == ReminderResult.Retry))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await MarkAsync(Keys(outcomes, ReminderResult.Sent), _sent, now, cancellationToken);
        await MarkAsync(Keys(outcomes, ReminderResult.Failed), _failed, now, cancellationToken);
        await ReleaseAsync(Keys(outcomes, ReminderResult.Released), cancellationToken);
        await RecordErrorsAsync(outcomes, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task PruneAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        db.ReminderDeliveries.Where(delivery => delivery.CreatedAt < before).ExecuteDeleteAsync(cancellationToken);

    private Task MarkAsync(List<ReminderKey> keys, string status, DateTimeOffset now, CancellationToken cancellationToken) =>
        keys.Count == 0
            ? Task.CompletedTask
            : db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE reminder_deliveries AS d SET status = {status}, finished_at = {now}
                FROM unnest({TaskIds(keys)}::uuid[], {Times(keys)}::timestamp without time zone[]) AS k(task_id, reminder_at)
                WHERE d.task_id = k.task_id AND d.reminder_at = k.reminder_at
                """,
                cancellationToken);

    private Task ReleaseAsync(List<ReminderKey> keys, CancellationToken cancellationToken) =>
        keys.Count == 0
            ? Task.CompletedTask
            : db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DELETE FROM reminder_deliveries AS d
                USING unnest({TaskIds(keys)}::uuid[], {Times(keys)}::timestamp without time zone[]) AS k(task_id, reminder_at)
                WHERE d.task_id = k.task_id AND d.reminder_at = k.reminder_at
                """,
                cancellationToken);

    // Ein Erfolg loescht den letzten Fehler, ein endgueltiger Fehlschlag setzt ihn (er gewinnt im selben Stapel).
    private async Task RecordErrorsAsync(IReadOnlyList<ReminderOutcome> outcomes, CancellationToken cancellationToken)
    {
        var errors = outcomes
            .Where(outcome => outcome.Result is ReminderResult.Sent or ReminderResult.Failed)
            .GroupBy(outcome => outcome.Result == ReminderResult.Failed ? outcome.Error : null)
            .OrderBy(group => group.Key is not null);
        foreach (var group in errors)
        {
            var owners = group.Select(outcome => outcome.OwnerId).Distinct().ToArray();
            var error = group.Key;
            await db.NtfySettings
                .Where(settings => owners.Contains(settings.UserId))
                .ExecuteUpdateAsync(setters => setters.SetProperty(settings => settings.LastError, error), cancellationToken);
        }
    }

    private static List<ReminderKey> Keys(IEnumerable<ReminderOutcome> outcomes, ReminderResult result) =>
        [.. outcomes.Where(outcome => outcome.Result == result).Select(outcome => outcome.Key)];

    private static Guid[] TaskIds(IEnumerable<ReminderKey> keys) => [.. keys.Select(key => key.TaskId)];

    // Lokale Zeiten ohne Zeitzone: EF Core typisiert DateTime sonst als timestamp with time zone.
    private static NpgsqlParameter Times(IEnumerable<ReminderKey> keys) => new()
    {
        NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Timestamp,
        Value = keys.Select(key => DateTime.SpecifyKind(key.ReminderAt, DateTimeKind.Unspecified)).ToArray(),
    };

    private static NpgsqlParameter Local(DateTime value) => new()
    {
        NpgsqlDbType = NpgsqlDbType.Timestamp,
        Value = DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
    };
}
