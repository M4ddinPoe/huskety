using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Nutzt den System-Speicher und faellt auf die Datei zurueck, sobald er nicht verfuegbar ist
/// (zum Beispiel Linux ohne Secret Service). <see cref="IsFileFallback"/> sagt der Oberflaeche, dass sie hinweisen soll.
/// </summary>
internal sealed class FallbackSecretStore(ISecretStore primary, ISecretStore fallback) : ISecretStore
{
    private bool _usingFallback;

    public bool IsFileFallback => _usingFallback;

    public string? Load(string key) => Run(store => store.Load(key));

    public void Store(string key, string value) => Run(store =>
    {
        store.Store(key, value);
        return 0;
    });

    public void Remove(string key)
    {
        Run(store =>
        {
            store.Remove(key);
            return 0;
        });
    }

    private T Run<T>(Func<ISecretStore, T> action)
    {
        if (!_usingFallback)
        {
            try
            {
                return action(primary);
            }
            catch (SecretStoreException)
            {
                _usingFallback = true;
            }
        }

        return action(fallback);
    }
}
