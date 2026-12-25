using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Linux Secret Service (GNOME Keyring, KWallet) ueber das Werkzeug <c>secret-tool</c>. Das Geheimnis geht
/// ueber die Standardeingabe, nie ueber die Kommandozeile. Fehlt das Werkzeug oder der Dienst: <see cref="SecretStoreException"/>.
/// Der Prozess laeuft asynchron, damit ein Entsperr-Dialog des Schluesselbunds die Oberflaeche nicht blockiert.
/// </summary>
internal sealed class SecretToolStore : ISecretStore
{
    private const string _service = "huskety";

    public bool IsFileFallback => false;

    public async Task<string?> LoadAsync(string key)
    {
        var (code, output) = await RunAsync(["lookup", "service", _service, "key", key], null);

        // secret-tool haengt der Ausgabe ein Zeilenende an; das gehoert nicht zum Geheimnis.
        var secret = output.TrimEnd('\r', '\n');
        return code == 0 && secret.Length > 0 ? secret : null;
    }

    public async Task StoreAsync(string key, string value)
    {
        var (code, _) = await RunAsync(["store", "--label=Huskety", "service", _service, "key", key], value);
        if (code != 0)
        {
            throw new SecretStoreException("secret-tool konnte das Geheimnis nicht speichern.");
        }
    }

    public async Task RemoveAsync(string key) => _ = await RunAsync(["clear", "service", _service, "key", key], null);

    private static async Task<(int Code, string Output)> RunAsync(string[] arguments, string? input)
    {
        var info = new ProcessStartInfo("secret-tool")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(info) ?? throw new SecretStoreException("secret-tool startet nicht.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.StandardInput.WriteAsync(input ?? string.Empty);
            process.StandardInput.Close();
            await process.WaitForExitAsync();
            return (await error).Length > 0 && process.ExitCode != 0
                ? throw new SecretStoreException("secret-tool: Dienst nicht erreichbar.")
                : (process.ExitCode, await output);
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            throw new SecretStoreException("secret-tool ist nicht verfuegbar.", exception);
        }
    }
}
