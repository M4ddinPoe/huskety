using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Zeitpunkt und Geraet einer abgeholten Aenderung, dazu die eigene Geraete-ID. Entscheidet je Feld, welcher Wert gewinnt:
/// der neuere Zeitpunkt, bei Gleichstand die groessere Geraete-ID (als Text verglichen), sonst bleibt der lokale Wert.
/// </summary>
internal readonly record struct Stamp(DateTimeOffset At, Guid Device, Guid Own, bool Force)
{
    public Stamped<T> Merge<T>(Stamped<T> local, T value)
    {
        if (!Force && !Wins(local))
        {
            return local;
        }

        return new Stamped<T>(value, At, Device);
    }

    private bool Wins<T>(Stamped<T> local)
    {
        var order = At.CompareTo(local.UpdatedAt);
        if (order == 0)
        {
            order = string.CompareOrdinal(Device.ToString("D"), SyncDevice.Resolve(local.DeviceId, Own).ToString("D"));
        }

        return order > 0;
    }
}
