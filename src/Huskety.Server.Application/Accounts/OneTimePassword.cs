using System.Security.Cryptography;

namespace Huskety.Server.Application.Accounts;

/// <summary>Einmal-Passwort: 16 Zeichen ohne leicht verwechselbare Zeichen aus einem kryptografischen Zufallsgenerator.</summary>
internal static class OneTimePassword
{
    private const string _alphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
    private const int _length = 16;

    public static string Generate() => RandomNumberGenerator.GetString(_alphabet, _length);
}
