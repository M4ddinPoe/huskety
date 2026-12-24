using System.Security.Cryptography;
using System.Text;

namespace Huskety.Server.Application.Setup;

internal sealed class SetupCodeGate : ISetupCodeGate
{
    private const string _alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int _codeLength = 12;
    private const int _groupLength = 4;
    private const int _maxFailures = 5;

    private readonly Lock _lock = new();
    private string? _code;
    private string? _redeemedCode;
    private int _failures;

    public string Issue()
    {
        var code = new string(RandomNumberGenerator.GetItems<char>(_alphabet, _codeLength));
        lock (_lock)
        {
            _code = code;
            _redeemedCode = null;
            _failures = 0;
        }

        return string.Join('-', Enumerable.Range(0, _codeLength / _groupLength)
            .Select(group => code.Substring(group * _groupLength, _groupLength)));
    }

    public SetupCodeCheck Redeem(string code)
    {
        lock (_lock)
        {
            if (_code is null || _failures >= _maxFailures)
            {
                return SetupCodeCheck.Locked;
            }

            if (!Matches(_code, code))
            {
                _failures++;
                return SetupCodeCheck.Wrong;
            }

            _redeemedCode = _code;
            _code = null;
            return SetupCodeCheck.Accepted;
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

    private static bool Matches(string expected, string input)
    {
        var normalized = input.Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(normalized));
    }
}
