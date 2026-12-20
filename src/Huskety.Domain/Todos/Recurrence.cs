namespace Huskety.Domain.Todos;

/// <summary>
/// Wiederholungsregel einer Aufgabe. Das Datenmodell speichert sie bereits,
/// angezeigt oder ausgewertet wird sie erst in einer spaeteren Story.
/// </summary>
/// <param name="Interval">Anzahl der Einheiten zwischen zwei Wiederholungen; 0 bedeutet keine Wiederholung.</param>
/// <param name="Unit">Einheit des Intervalls.</param>
/// <param name="Weekdays">Bitmaske der Wochentage (Bit 0 = Sonntag ... Bit 6 = Samstag), 0 = nicht eingeschraenkt.</param>
/// <param name="EndsAt">Ende der Serie oder null fuer unbegrenzt.</param>
public sealed record Recurrence(int Interval, RecurrenceUnit Unit, int Weekdays, DateTimeOffset? EndsAt)
{
    public static Recurrence None { get; } = new(0, RecurrenceUnit.Day, 0, null);

    public bool IsRecurring => Interval > 0;
}
