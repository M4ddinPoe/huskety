using System.Security.Cryptography;

namespace Huskety.Server.Application.Accounts;

/// <summary>Einmal-Passwort: 16 Zeichen ohne leicht verwechselbare Zeichen aus einem kryptografischen Zufallsgenerator.</summary>
internal static class OneTimePassword
{
    /// <summary>Zeichenvorrat laut docs/festlegungen.md, ohne <c>I L O i l o 0 1</c>.</summary>
    internal const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    private const int _length = 16;

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, _length);
}
