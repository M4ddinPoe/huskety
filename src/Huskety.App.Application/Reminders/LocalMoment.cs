namespace Huskety.App.Application.Reminders;

/// <summary>Wandelt eine Wanduhrzeit ohne Zeitzone in einen Zeitpunkt einer Zeitzone um.</summary>
internal static class LocalMoment
{
    /// <summary>
    /// Liegt <paramref name="local"/> in einer Zeitumstellungsluecke, gilt die erste gueltige Minute danach (02:30 wird 03:00).
    /// Gibt es die Zeit bei der Rueckstellung doppelt, gilt das erste Auftreten (der groessere Versatz).
    /// </summary>
    public static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
    {
        var wall = FirstValid(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
        var offset = zone.IsAmbiguousTime(wall) ? zone.GetAmbiguousTimeOffsets(wall).Max() : zone.GetUtcOffset(wall);
        return new DateTimeOffset(wall, offset);
    }

    private static DateTime FirstValid(DateTime wall, TimeZoneInfo zone)
    {
        if (!zone.IsInvalidTime(wall))
        {
            return wall;
        }

        var candidate = new DateTime(wall.Ticks - (wall.Ticks % TimeSpan.TicksPerMinute), DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(candidate))
        {
            candidate = candidate.AddMinutes(1);
        }

        return candidate;
    }
}
