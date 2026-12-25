namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Sicherer Speicher des Geraets fuer Geheimnisse (Sitzungstoken): Android Keystore, Windows DPAPI,
/// macOS-Schluesselbund, Linux Secret Service. Tokens liegen nie in der SQLite-Datenbank.
/// Alle Zugriffe sind asynchron, weil der System-Speicher blockieren kann (Prozess, Entsperr-Dialog, Datei).
/// Fehler des Speichers werden als <see cref="SecretStoreException"/> gemeldet.
/// </summary>
public interface ISecretStore
{
    /// <summary>Wahr, wenn nur eine Datei mit eingeschraenkten Rechten zur Verfuegung steht (kein System-Speicher).</summary>
    bool IsFileFallback { get; }

    Task<string?> LoadAsync(string key);

    Task StoreAsync(string key, string value);

    Task RemoveAsync(string key);
}
