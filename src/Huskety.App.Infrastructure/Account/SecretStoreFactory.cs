using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Waehlt den Speicher fuer Geheimnisse je Betriebssystem. Windows: DPAPI, macOS: Schluesselbund,
/// Linux: Secret Service mit Datei (Rechte 600) als Rueckfall. Android: der Kopf bringt den Keystore mit
/// (bis dahin die Datei im privaten App-Speicher).
/// </summary>
internal static class SecretStoreFactory
{
    public static ISecretStore Create(IDatabasePathProvider paths)
    {
        var folder = Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty;
        if (OperatingSystem.IsWindows())
        {
            return new ProtectedSecretStore(new FileSecretStore(Path.Combine(folder, "secrets.dpapi.json")), new DpapiProtector());
        }

        var file = new FileSecretStore(Path.Combine(folder, "secrets.json"));
        if (OperatingSystem.IsMacOS())
        {
            return new FallbackSecretStore(new KeychainSecretStore(), file);
        }

        return OperatingSystem.IsLinux() ? new FallbackSecretStore(new SecretToolStore(), file) : file;
    }
}
