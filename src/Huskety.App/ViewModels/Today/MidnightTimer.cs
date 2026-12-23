namespace Huskety.App.ViewModels.Today;

/// <summary>
/// Ruft <paramref name="elapsed"/> jeweils um die naechste lokale Mitternacht des Geraets auf.
/// Die Zeit kommt nur vom <see cref="TimeProvider"/>, damit sich der Ablauf testen laesst.
/// </summary>
internal sealed class MidnightTimer(TimeProvider time, Action elapsed) : IDisposable
{
    private static readonly TimeSpan _minimumDelay = TimeSpan.FromSeconds(1);

    private readonly object _lock = new();
    private ITimer? _timer;
    private bool _disposed;

    /// <summary>Startet den Zeitgeber neu; ein laufender wird ersetzt. Aufruf auch nach dem Aufwachen des Geraets sinnvoll.</summary>
    public void Restart()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _timer?.Dispose();
            _timer = time.CreateTimer(_ => OnElapsed(), null, UntilNextMidnight(), Timeout.InfiniteTimeSpan);
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void OnElapsed()
    {
        try
        {
            elapsed();
        }
        finally
        {
            Restart();
        }
    }

    private TimeSpan UntilNextMidnight()
    {
        var zone = time.LocalTimeZone;
        var now = time.GetUtcNow();
        var next = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
        while (zone.IsInvalidTime(next))
        {
            next = next.AddHours(1);
        }

        var delay = new DateTimeOffset(ToUtc(next, zone), TimeSpan.Zero) - now;
        return delay < _minimumDelay ? _minimumDelay : delay;
    }

    /// <summary>Bei doppelter Mitternacht (Zeitumstellung im Herbst) zaehlt das erste Auftreten, also der groesste UTC-Offset.</summary>
    private static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        if (!zone.IsAmbiguousTime(local))
        {
            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }

        var offset = zone.GetAmbiguousTimeOffsets(local).Max();
        return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
    }
}
