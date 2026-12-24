namespace Huskety.Server.Application.Auth;

/// <summary>Fehlversuche eines Kontos. Jede weitere Sperre dauert doppelt so lange: 15, 30, dann 60 Minuten.</summary>
internal sealed class LoginFailures
{
    private const int _maxFailures = 5;
    private static readonly TimeSpan _window = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan _maxWait = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan _memory = TimeSpan.FromHours(24);

    private readonly Queue<DateTimeOffset> _attempts = new();
    private TimeSpan _nextWait = _window;

    public DateTimeOffset BlockedUntil { get; private set; }

    public void Add(DateTimeOffset now)
    {
        while (_attempts.TryPeek(out var oldest) && now - oldest >= _window)
        {
            _attempts.Dequeue();
        }

        _attempts.Enqueue(now);
        if (_attempts.Count < _maxFailures)
        {
            return;
        }

        _attempts.Clear();
        BlockedUntil = now + _nextWait;
        _nextWait = _nextWait * 2 < _maxWait ? _nextWait * 2 : _maxWait;
    }

    /// <summary>Nach einer Sperre bleibt das Konto einen Tag gemerkt, damit die Wartezeit weiter waechst.</summary>
    public bool IsExpired(DateTimeOffset now) =>
        now - BlockedUntil >= _memory && _attempts.All(attempt => now - attempt >= _window);
}
