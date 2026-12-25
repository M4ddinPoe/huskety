namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Sicherer Speicher des Geraets fuer Geheimnisse (Sitzungstoken): Android Keystore, Windows DPAPI,
/// macOS-Schluesselbund, Linux Secret Service. Tokens liegen nie in der SQLite-Datenbank.
/// Alle Zugriffe sind asynchron, weil der System-Speicher blockieren kann (Prozess, Entsperr-Dialog, Datei).
/// Fehler und Zeitueberschreitungen des Speichers werden als <see cref="SecretStoreException"/> gemeldet,
/// ein Abbruch durch den Aufrufer als <see cref="OperationCanceledException"/>.
/// </summary>
public interface ISecretStore
{
    /// <summary>Wahr, wenn nur eine Datei mit eingeschraenkten Rechten zur Verfuegung steht (kein System-Speicher).</summary>
    bool IsFileFallback { get; }

    Task<string?> LoadAsync(string key, CancellationToken cancellationToken);

    Task StoreAsync(string key, string value, CancellationToken cancellationToken);

    Task RemoveAsync(string key, CancellationToken cancellationToken);
}
