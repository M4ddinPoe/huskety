using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Nutzt den System-Speicher und weicht fuer den einzelnen Zugriff auf die Datei aus, wenn er nicht verfuegbar ist
/// (zum Beispiel Linux ohne Secret Service oder gesperrter Schluesselbund). Jeder Zugriff versucht zuerst wieder den
/// System-Speicher, ein voruebergehender Ausfall verdraengt ihn also nicht dauerhaft. <see cref="IsFileFallback"/>
/// sagt der Oberflaeche, dass der letzte Zugriff auf der Datei lag und sie hinweisen soll.
/// </summary>
internal sealed class FallbackSecretStore(ISecretStore primary, ISecretStore fallback) : ISecretStore
{
    private volatile bool _usedFallback;

    public bool IsFileFallback => _usedFallback;

    public async Task<string?> LoadAsync(string key)
    {
        try
        {
            var value = await primary.LoadAsync(key);
            if (value is not null)
            {
                _usedFallback = false;
                return value;
            }
        }
        catch (SecretStoreException)
        {
            _usedFallback = true;
            return await fallback.LoadAsync(key);
        }

        // Ein Token aus einem frueheren Ausfall liegt noch in der Datei.
        var stored = await fallback.LoadAsync(key);
        _usedFallback = stored is not null;
        return stored;
    }

    public async Task StoreAsync(string key, string value)
    {
        try
        {
            await primary.StoreAsync(key, value);
        }
        catch (SecretStoreException)
        {
            _usedFallback = true;
            await fallback.StoreAsync(key, value);
            return;
        }

        _usedFallback = false;

        // Keine zweite, veraltete Kopie in der Datei zuruecklassen.
        await TryRemoveFromFallbackAsync(key);
    }

    public async Task RemoveAsync(string key)
    {
        var primaryFailed = false;
        try
        {
            await primary.RemoveAsync(key);
        }
        catch (SecretStoreException)
        {
            primaryFailed = true;
        }

        await fallback.RemoveAsync(key);
        if (primaryFailed)
        {
            _usedFallback = true;
        }
    }

    private async Task TryRemoveFromFallbackAsync(string key)
    {
        try
        {
            await fallback.RemoveAsync(key);
        }
        catch (SecretStoreException)
        {
            // Die Datei ist nur ein Rueckfall; ein Fehler dort darf das erfolgreiche Speichern nicht kippen.
        }
    }
}
