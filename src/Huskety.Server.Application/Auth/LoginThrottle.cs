namespace Huskety.Server.Application.Auth;

/// <summary>Haelt die Fehlversuche im Speicher. Ein Neustart setzt sie zurueck.</summary>
internal sealed class LoginThrottle(TimeProvider time) : ILoginThrottle
{
    private static readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, LoginFailures> _accounts = new(StringComparer.Ordinal);
    private DateTimeOffset _nextCleanup;

    public TimeSpan? TryEnter(string account)
    {
        var now = time.GetUtcNow();
        lock (_lock)
        {
            RemoveExpired(now);
            if (!_accounts.TryGetValue(account, out var failures))
            {
                failures = new LoginFailures();
                _accounts.Add(account, failures);
            }

            if (failures.BlockedUntil > now)
            {
                return failures.BlockedUntil - now;
            }

            failures.Add(now);
            return null;
        }
    }

    public void Reset(string account)
    {
        lock (_lock)
        {
            _accounts.Remove(account);
        }
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        if (now < _nextCleanup)
        {
            return;
        }

        _nextCleanup = now + _cleanupInterval;
        foreach (var (account, failures) in _accounts)
        {
            if (failures.IsExpired(now))
            {
                _accounts.Remove(account);
            }
        }
    }
}
