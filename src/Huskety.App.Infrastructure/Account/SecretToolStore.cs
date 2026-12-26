using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Linux Secret Service (GNOME Keyring, KWallet) ueber das Werkzeug <c>secret-tool</c>. Das Geheimnis geht
/// ueber die Standardeingabe, nie ueber die Kommandozeile. Fehlt das Werkzeug oder der Dienst: <see cref="SecretStoreException"/>.
/// Exit-Code ungleich 0 mit leerer Fehlerausgabe heisst "kein Eintrag" und ist beim Laden und Entfernen kein Fehler;
/// mit Fehlerausgabe ist der Dienst nicht erreichbar.
/// </summary>
internal sealed class SecretToolStore(ISecretToolRunner runner) : ISecretStore
{
    private const string _service = "huskety";

    public SecretToolStore()
        : this(new SecretToolProcessRunner())
    {
    }

    public bool IsFileFallback => false;

    public async Task<string?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        var result = await RunAsync(["lookup", "service", _service, "key", key], null, cancellationToken);

        // secret-tool haengt der Ausgabe ein Zeilenende an; das gehoert nicht zum Geheimnis.
        var secret = result.Output.TrimEnd('\r', '\n');
        return result.ExitCode == 0 && secret.Length > 0 ? secret : null;
    }

    public async Task StoreAsync(string key, string value, CancellationToken cancellationToken)
    {
        var result = await RunAsync(["store", "--label=Huskety", "service", _service, "key", key], value, cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new SecretStoreException("secret-tool konnte das Geheimnis nicht speichern.");
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        // Exit 1 ohne Fehlerausgabe: es gab nichts zu entfernen, das Ziel ist erreicht.
        await RunAsync(["clear", "service", _service, "key", key], null, cancellationToken);
    }

    private async Task<SecretToolResult> RunAsync(string[] arguments, string? input, CancellationToken cancellationToken)
    {
        var result = await runner.RunAsync(arguments, input, cancellationToken);
        return result.ExitCode != 0 && result.Error.Length > 0
            ? throw new SecretStoreException("secret-tool: Dienst nicht erreichbar.")
            : result;
    }
}
