using System.Runtime.ExceptionServices;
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

    public async Task<string?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var value = await primary.LoadAsync(key, cancellationToken);
            if (value is not null)
            {
                _usedFallback = false;
                return value;
            }
        }
        catch (SecretStoreException)
        {
            _usedFallback = true;
            return await fallback.LoadAsync(key, cancellationToken);
        }

        // Ein Token aus einem frueheren Ausfall liegt noch in der Datei.
        var stored = await fallback.LoadAsync(key, cancellationToken);
        _usedFallback = stored is not null;
        return stored;
    }

    public async Task StoreAsync(string key, string value, CancellationToken cancellationToken)
    {
        try
        {
            await primary.StoreAsync(key, value, cancellationToken);
        }
        catch (SecretStoreException)
        {
            _usedFallback = true;
            await fallback.StoreAsync(key, value, cancellationToken);
            return;
        }

        _usedFallback = false;

        // Keine zweite, veraltete Kopie in der Datei zuruecklassen.
        await TryRemoveFromFallbackAsync(key, cancellationToken);
    }

    /// <summary>
    /// Entfernt das Geheimnis aus beiden Speichern. Schlaegt einer fehl, wird der andere trotzdem versucht und der
    /// Fehler danach gemeldet: Erfolg darf nur heissen, dass nirgends mehr ein Token liegt.
    /// </summary>
    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        SecretStoreException? failure = null;
        try
        {
            await primary.RemoveAsync(key, cancellationToken);
        }
        catch (SecretStoreException exception)
        {
            failure = exception;
            _usedFallback = true;
        }

        await fallback.RemoveAsync(key, cancellationToken);
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private async Task TryRemoveFromFallbackAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await fallback.RemoveAsync(key, cancellationToken);
        }
        catch (SecretStoreException)
        {
            // Die Datei ist nur ein Rueckfall; ein Fehler dort darf das erfolgreiche Speichern nicht kippen.
        }
    }
}
