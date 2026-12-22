namespace Huskety.App.Application.Reminders;

/// <summary>
/// Die Erinnerung einer Aufgabe als Wanduhrzeit ohne Zeitzone: entweder fester Tag mit Uhrzeit
/// oder <paramref name="MinutesBefore"/> Minuten vor der Faelligkeit.
/// </summary>
public sealed record ReminderDto(DateOnly? Date, TimeOnly? Time, int? MinutesBefore)
{
    public static ReminderDto At(DateOnly date, TimeOnly time) => new(date, time, null);

    public static ReminderDto Before(int minutes) => new(null, null, minutes);
}
