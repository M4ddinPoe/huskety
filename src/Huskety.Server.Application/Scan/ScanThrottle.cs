namespace Huskety.Server.Application.Scan;

/// <summary>
/// Hoechstens <see cref="MaxScans"/> Scans je Konto in einem gleitenden Fenster von einer Stunde. Haelt die Zeitpunkte im
/// Speicher, ein Neustart setzt sie zurueck. Pruefen und Zaehlen geschehen unter einer Sperre, parallele Scans
/// koennen die Grenze also nicht ueberschreiten.
/// </summary>
internal sealed class ScanThrottle(TimeProvider time) : IScanThrottle
{
    public const int MaxScans = 20;

    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private static readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _accounts = [];
    private DateTimeOffset _nextCleanup;

    public TimeSpan? TryEnter(Guid userId)
    {
        var now = time.GetUtcNow();
        lock (_lock)
        {
            RemoveExpired(now);
            if (!_accounts.TryGetValue(userId, out var scans))
            {
                scans = new Queue<DateTimeOffset>();
                _accounts.Add(userId, scans);
            }

            Prune(scans, now);
            if (scans.Count >= MaxScans)
            {
                return scans.Peek() + Window - now;
            }

            scans.Enqueue(now);
            return null;
        }
    }

    private static void Prune(Queue<DateTimeOffset> scans, DateTimeOffset now)
    {
        while (scans.TryPeek(out var oldest) && oldest + Window <= now)
        {
            scans.Dequeue();
        }
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        if (now < _nextCleanup)
        {
            return;
        }

        _nextCleanup = now + _cleanupInterval;
        foreach (var (userId, scans) in _accounts)
        {
            Prune(scans, now);
            if (scans.Count == 0)
            {
                _accounts.Remove(userId);
            }
        }
    }
}
