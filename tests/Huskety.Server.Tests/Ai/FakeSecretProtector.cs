using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests.Ai;

/// <summary>Kehrt den Text um und setzt ein Praefix davor. Alles ohne Praefix gilt als nicht entschluesselbar.</summary>
internal sealed class FakeSecretProtector : ISecretProtector
{
    private const string _prefix = "geschuetzt:";

    public string Protect(string secret) => _prefix + new string(secret.Reverse().ToArray());

    public string? Unprotect(string protectedSecret) =>
        protectedSecret.StartsWith(_prefix, StringComparison.Ordinal)
            ? new string(protectedSecret[_prefix.Length..].Reverse().ToArray())
            : null;
}
