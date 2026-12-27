using System.Security.Cryptography;

namespace Huskety.Server.Application.Auth;

/// <summary>Persoenliches Zugriffstoken: <c>hky_</c> und 32 zufaellige Zeichen. In der Datenbank steht nur der Hash.</summary>
internal static class AccessTokenValue
{
    public const string Prefix = "hky_";

    private const int _randomLength = 32;
    private const string _alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    public static (string Value, string Hash) Generate()
    {
        var value = Prefix + RandomNumberGenerator.GetString(_alphabet, _randomLength);
        return (value, SessionToken.Hash(value));
    }

    public static bool LooksLikeAccessToken(string token) => token.StartsWith(Prefix, StringComparison.Ordinal);
}
