namespace Huskety.App.Application.Reminders;

/// <summary>Eine geplante Erinnerung: <paramref name="LocalAt"/> ist die gespeicherte Wanduhrzeit, <paramref name="At"/> der Zeitpunkt in der aktuellen Zeitzone.</summary>
public sealed record PlannedReminderDto(Guid TaskId, string Title, DateTime LocalAt, DateTimeOffset At);
