namespace Huskety.Server.Application.Todos;

internal static class StorageClock
{
    private const long _ticksPerMicrosecond = 10;

    /// <summary>
    /// Jetzt, auf Mikrosekunden gekuerzt wie die Datenbank speichert. So liefern Anlegen und spaeteres Lesen
    /// denselben Zeitstempel.
    /// </summary>
    public static DateTimeOffset StorageNow(this TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new DateTimeOffset(now.Ticks - (now.Ticks % _ticksPerMicrosecond), now.Offset);
    }
}
