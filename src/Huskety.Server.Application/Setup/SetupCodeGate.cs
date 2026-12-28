using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Huskety.Server.Application.Setup;

/// <summary>
/// Haelt den Einrichtungscode und die Fehlversuche je Quelladresse im Speicher. Ein Neustart setzt beides zurueck.
/// </summary>
internal sealed class SetupCodeGate(TimeProvider time) : ISetupCodeGate
{
    private const string _alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int _codeLength = 12;
    private const int _groupLength = 4;
    private const int _maxFailures = 5;

    private static readonly TimeSpan _validity = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan _failureWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan _lockDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, List<DateTimeOffset>> _failures = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _lockedUntil = new(StringComparer.Ordinal);
    private string? _code;
    private string? _redeemedCode;
    private DateTimeOffset _expiresAt;
    private DateTimeOffset _nextCleanup;

    public bool IsOpen
    {
        get
        {
            lock (_lock)
            {
                return _code is not null;
            }
        }
    }

    public IssuedSetupCode Issue()
    {
        var code = new string(RandomNumberGenerator.GetItems<char>(_alphabet, _codeLength));
        var expiresAt = time.GetUtcNow() + _validity;
        lock (_lock)
        {
            _code = code;
            _redeemedCode = null;
            _expiresAt = expiresAt;
            _failures.Clear();
            _lockedUntil.Clear();
        }

        var grouped = string.Join('-', Enumerable.Range(0, _codeLength / _groupLength)
            .Select(group => code.Substring(group * _groupLength, _groupLength)));
        return new IssuedSetupCode(grouped, expiresAt);
    }

    public SetupCodeResult Redeem(string code, IPAddress? source)
    {
        var key = SetupSourceKey.Of(source);
        var now = time.GetUtcNow();
        lock (_lock)
        {
            RemoveExpired(now);
            if (_lockedUntil.TryGetValue(key, out var until) && until > now)
            {
                return new SetupCodeResult(SetupCodeCheck.Locked, RetryAfter: until - now);
            }

            // Ein abgelaufener oder gerade verwendeter Code wird wie ein falscher abgelehnt, zaehlt aber nicht.
            if (_code is null || now >= _expiresAt)
            {
                return new SetupCodeResult(SetupCodeCheck.Wrong);
            }

            if (!Matches(_code, code))
            {
                return new SetupCodeResult(SetupCodeCheck.Wrong, NewLock: CountFailure(key, now));
            }

            _redeemedCode = _code;
            _code = null;
            return new SetupCodeResult(SetupCodeCheck.Accepted);
        }
    }

    public void Restore()
    {
        lock (_lock)
        {
            _code ??= _redeemedCode;
            _redeemedCode = null;
        }
    }

    /// <returns>Die Sperrdauer, wenn dieser Fehlversuch die Adresse sperrt, sonst null.</returns>
    private TimeSpan? CountFailure(string key, DateTimeOffset now)
    {
        if (!_failures.TryGetValue(key, out var failures))
        {
            failures = [];
            _failures.Add(key, failures);
        }

        failures.RemoveAll(failure => failure <= now - _failureWindow);
        failures.Add(now);
        if (failures.Count < _maxFailures)
        {
            return null;
        }

        _failures.Remove(key);
        _lockedUntil[key] = now + _lockDuration;
        return _lockDuration;
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        if (now < _nextCleanup)
        {
            return;
        }

        _nextCleanup = now + _cleanupInterval;
        foreach (var (key, failures) in _failures)
        {
            failures.RemoveAll(failure => failure <= now - _failureWindow);
            if (failures.Count == 0)
            {
                _failures.Remove(key);
            }
        }

        foreach (var (key, until) in _lockedUntil)
        {
            if (until <= now)
            {
                _lockedUntil.Remove(key);
            }
        }
    }

    private static bool Matches(string expected, string input)
    {
        var normalized = input.Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(normalized));
    }
}
