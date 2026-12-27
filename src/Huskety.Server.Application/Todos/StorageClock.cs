namespace Huskety.Server.Application.Todos;

internal static class StorageClock
{
    private const long _ticksPerMicrosecond = 10;

    /// <summary>
    /// Jetzt, auf Mikrosekunden gekuerzt wie die Datenbank speichert. So liefern Anlegen und spaeteres Lesen
    /// denselben Zeitstempel.
    /// </summary>
    public static DateTimeOffset StorageNow(this TimeProvider time) => time.GetUtcNow().StorageTruncated();

    /// <summary>Auf Mikrosekunden gekuerzt, wie die Datenbank speichert (Offset bleibt, erwartet wird UTC).</summary>
    public static DateTimeOffset StorageTruncated(this DateTimeOffset value) =>
        new(value.Ticks - (value.Ticks % _ticksPerMicrosecond), value.Offset);
}
