namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Sicherer Speicher des Geraets fuer Geheimnisse (Sitzungstoken): Android Keystore, Windows DPAPI,
/// macOS-Schluesselbund, Linux Secret Service. Tokens liegen nie in der SQLite-Datenbank.
/// </summary>
public interface ISecretStore
{
    /// <summary>Wahr, wenn nur eine Datei mit eingeschraenkten Rechten zur Verfuegung steht (kein System-Speicher).</summary>
    bool IsFileFallback { get; }

    string? Load(string key);

    void Store(string key, string value);

    void Remove(string key);
}
