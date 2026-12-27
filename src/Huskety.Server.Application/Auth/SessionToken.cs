using System.Security.Cryptography;
using System.Text;

namespace Huskety.Server.Application.Auth;

/// <summary>Zufaelliges Sitzungstoken (32 Byte) und sein SHA-256-Hash, der allein in der Datenbank steht.</summary>
internal static class SessionToken
{
    private const int _tokenBytes = 32;

    public static (string Value, string Hash) Generate()
    {
        var value = Base64UrlEncode(RandomNumberGenerator.GetBytes(_tokenBytes));
        return (value, Hash(value));
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
