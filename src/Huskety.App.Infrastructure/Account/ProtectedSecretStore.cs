using System.Security.Cryptography;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Speichert Geheimnisse verschluesselt (Windows DPAPI) in einer Datei; ohne den Windows-Nutzer nicht lesbar.</summary>
internal sealed class ProtectedSecretStore(ISecretStore inner, IBlobProtector protector) : ISecretStore
{
    public bool IsFileFallback => false;

    public async Task<string?> LoadAsync(string key)
    {
        var stored = await inner.LoadAsync(key);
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

    public async Task StoreAsync(string key, string value)
    {
        string protectedValue;
        try
        {
            protectedValue = Convert.ToBase64String(protector.Protect(Encoding.UTF8.GetBytes(value)));
        }
        catch (CryptographicException exception)
        {
            throw new SecretStoreException("Das Geheimnis konnte nicht verschluesselt werden.", exception);
        }

        await inner.StoreAsync(key, protectedValue);
    }

    public Task RemoveAsync(string key) => inner.RemoveAsync(key);
}
