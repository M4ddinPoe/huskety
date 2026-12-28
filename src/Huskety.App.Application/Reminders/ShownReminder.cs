namespace Huskety.App.Application.Reminders;

/// <summary>
/// Kennung einer gemeldeten Erinnerung: Aufgabe plus gespeicherte Wanduhrzeit. Wird die Erinnerung verschoben, ist es eine
/// neue; ein Wechsel der Zeitzone aendert die Wanduhrzeit nicht und meldet daher nicht erneut.
/// </summary>
public sealed record ShownReminder(Guid TaskId, DateTime LocalAt)
{
    public static ShownReminder Of(PlannedReminderDto reminder)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        return new ShownReminder(reminder.TaskId, DateTime.SpecifyKind(reminder.LocalAt, DateTimeKind.Unspecified));
    }
}
