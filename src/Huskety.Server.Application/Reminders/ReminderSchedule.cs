namespace Huskety.Server.Application.Reminders;

/// <summary>Zeitregeln der ntfy-Erinnerungen.</summary>
public static class ReminderSchedule
{
    /// <summary>So oft prueft der Hintergrunddienst auf faellige Erinnerungen.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>Aeltere Erinnerungen werden nicht mehr gesendet, auch nicht nach einem Neustart.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);

    /// <summary>
    /// Wartezeit nach dem 1., 2., 3. und 4. Versuch. Versuche also bei 0, 2, 5 und 9 Minuten: drei weitere innerhalb von
    /// 10 Minuten. Jede Wartezeit ist laenger als das Zeitlimit eines Aufrufs (60 Sekunden), sie dient waehrend des
    /// Versuchs als Sperre gegen andere Instanzen. Die letzte ist nur diese Sperre, danach folgt kein Versuch mehr.
    /// </summary>
    public static readonly IReadOnlyList<TimeSpan> RetryDelays =
        [TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(2)];

    /// <summary>
    /// Zustellungen bleiben so lange erhalten. Laenger als jede moegliche Verschiebung durch einen Wechsel der Zeitzone
    /// (hoechstens 26 Stunden) plus <see cref="MaxAge"/>, damit eine zugestellte Erinnerung nie erneut faellig wird.
    /// </summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(3);

    // Groesster Abstand einer Zeitzone zu UTC (+14 bzw. -12 Stunden), mit Reserve.
    private static readonly TimeSpan _zoneSpread = TimeSpan.FromHours(15);

    // Erinnerungen sind minutengenau, Luecken der Sommerzeit enden auf einer vollen Minute.
    private static readonly TimeSpan _gapStep = TimeSpan.FromMinutes(1);

    /// <summary>Lokale Zeitspanne, in der faellige Erinnerungen in irgendeiner Zeitzone liegen koennen.</summary>
    public static (DateTime Earliest, DateTime Latest) LocalWindow(DateTimeOffset now)
    {
        var utc = DateTime.SpecifyKind(now.UtcDateTime, DateTimeKind.Unspecified);
        return (utc - MaxAge - _zoneSpread, utc + _zoneSpread);
    }

    /// <summary>Faellig ist eine Erinnerung ab ihrem Zeitpunkt und hoechstens <see cref="MaxAge"/> lang.</summary>
    public static bool IsDue(DateTimeOffset dueAt, DateTimeOffset now) => dueAt <= now && now - dueAt <= MaxAge;

    /// <summary>
    /// Zeitpunkt einer lokalen Erinnerungszeit in der Zeitzone des Kontos. Faellt sie in eine Luecke der Sommerzeit, gilt das
    /// Ende der Luecke; gibt es sie zweimal, gilt die erste.
    /// </summary>
    public static DateTimeOffset DueAt(DateTime local, TimeZoneInfo zone)
    {
        var wall = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(wall))
        {
            wall += _gapStep;
        }

        var offset = zone.IsAmbiguousTime(wall) ? zone.GetAmbiguousTimeOffsets(wall).Max() : zone.GetUtcOffset(wall);
        return new DateTimeOffset(wall - offset, TimeSpan.Zero);
    }
}
