namespace Huskety.App.Application.Reminders;

/// <summary>
/// Die Erinnerung einer Aufgabe als Wanduhrzeit ohne Zeitzone. Gelesen wird immer ein fester Tag mit Uhrzeit.
/// Zum Setzen darf auch <paramref name="MinutesBefore"/> (Schnellwahl "Minuten vor der Faelligkeit") angegeben werden;
/// der Dienst rechnet sie einmalig in einen festen Zeitpunkt um.
/// </summary>
public sealed record ReminderDto(DateOnly? Date, TimeOnly? Time, int? MinutesBefore)
{
    public static ReminderDto At(DateOnly date, TimeOnly time) => new(date, time, null);

    public static ReminderDto Before(int minutes) => new(null, null, minutes);
}
