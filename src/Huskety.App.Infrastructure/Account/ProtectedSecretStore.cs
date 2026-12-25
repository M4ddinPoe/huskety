using System.Security.Cryptography;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Speichert Geheimnisse verschluesselt (Windows DPAPI) in einer Datei; ohne den Windows-Nutzer nicht lesbar.</summary>
internal sealed class ProtectedSecretStore(ISecretStore inner, IBlobProtector protector) : ISecretStore
{
    public bool IsFileFallback => false;

    public string? Load(string key)
    {
        var stored = inner.Load(key);
        if (stored is null)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(protector.Unprotect(Convert.FromBase64String(stored)));
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return null;
        }
    }

    public void Store(string key, string value) =>
        inner.Store(key, Convert.ToBase64String(protector.Protect(Encoding.UTF8.GetBytes(value))));

    public void Remove(string key) => inner.Remove(key);
}
