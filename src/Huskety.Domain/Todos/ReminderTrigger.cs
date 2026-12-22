namespace Huskety.Domain.Todos;

/// <summary>
/// Wann eine Erinnerung ausloest, als Wanduhrzeit ohne Zeitzone (9 Uhr bleibt 9 Uhr):
/// entweder zu einem festen Tag und einer Uhrzeit oder eine Anzahl Minuten vor der Faelligkeit der Aufgabe.
/// </summary>
public sealed record ReminderTrigger
{
    private ReminderTrigger(DateOnly? date, TimeOnly? time, int? minutesBefore)
    {
        Date = date;
        Time = time;
        MinutesBefore = minutesBefore;
    }

    public DateOnly? Date { get; }

    public TimeOnly? Time { get; }

    /// <summary>Minuten vor der Faelligkeit; null bei einer festen Zeit.</summary>
    public int? MinutesBefore { get; }

    public bool IsRelative => MinutesBefore is not null;

    public static ReminderTrigger At(DateOnly date, TimeOnly time) => new(date, time, null);

    public static ReminderTrigger Before(int minutes) =>
        minutes < 0 ? throw new ArgumentOutOfRangeException(nameof(minutes)) : new(null, null, minutes);

    /// <summary>Stellt eine gespeicherte Erinnerung wieder her; eine unvollstaendige Zeile gilt als "zur Faelligkeit".</summary>
    public static ReminderTrigger Restore(DateOnly? date, TimeOnly? time, int? minutesBefore)
    {
        if (minutesBefore is { } minutes)
        {
            return Before(minutes);
        }

        return date is { } day && time is { } clock ? At(day, clock) : Before(0);
    }
}
