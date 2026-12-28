namespace Huskety.Domain.Todos;

/// <summary>
/// Vergibt Zeitstempel je Feld streng monoton: Ein Geraet schreibt dasselbe Feld nie zweimal mit gleichem Zeitstempel.
/// Der Tie-Break ueber die Geraete-ID reicht damit immer aus. Ein Schritt ist eine Mikrosekunde, die kleinste Einheit,
/// die der Server speichert.
/// </summary>
public static class StampClock
{
    /// <summary>Kleinster Abstand zweier Zeitstempel desselben Feldes.</summary>
    public static readonly TimeSpan Tick = TimeSpan.FromTicks(10);

    /// <summary><paramref name="now"/>, wenn es nach <paramref name="last"/> liegt, sonst <paramref name="last"/> plus ein Schritt.</summary>
    public static DateTimeOffset Next(DateTimeOffset now, DateTimeOffset last) => now > last ? now : last + Tick;
}
