using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Linux Secret Service (GNOME Keyring, KWallet) ueber das Werkzeug <c>secret-tool</c>. Das Geheimnis geht
/// ueber die Standardeingabe, nie ueber die Kommandozeile. Fehlt das Werkzeug oder der Dienst: <see cref="SecretStoreException"/>.
/// Der Prozess laeuft asynchron, damit ein Entsperr-Dialog des Schluesselbunds die Oberflaeche nicht blockiert;
/// ein Abbruch oder das Zeitlimit beendet den Prozess.
/// </summary>
internal sealed class SecretToolStore : ISecretStore
{
    private const string _service = "huskety";

    public bool IsFileFallback => false;

    public async Task<string?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        var (code, output) = await RunAsync(["lookup", "service", _service, "key", key], null, cancellationToken);

        // secret-tool haengt der Ausgabe ein Zeilenende an; das gehoert nicht zum Geheimnis.
        var secret = output.TrimEnd('\r', '\n');
        return code == 0 && secret.Length > 0 ? secret : null;
    }

    public async Task StoreAsync(string key, string value, CancellationToken cancellationToken)
    {
        var (code, _) = await RunAsync(["store", "--label=Huskety", "service", _service, "key", key], value, cancellationToken);
        if (code != 0)
        {
            throw new SecretStoreException("secret-tool konnte das Geheimnis nicht speichern.");
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        var (code, _) = await RunAsync(["clear", "service", _service, "key", key], null, cancellationToken);
        if (code != 0)
        {
            throw new SecretStoreException("secret-tool konnte das Geheimnis nicht entfernen.");
        }
    }

    private static async Task<(int Code, string Output)> RunAsync(string[] arguments, string? input, CancellationToken cancellationToken)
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

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SecretStoreTimeout.Limit);
        try
        {
            using var process = Process.Start(info) ?? throw new SecretStoreException("secret-tool startet nicht.");
            return await RunProcessAsync(process, input, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SecretStoreException("secret-tool antwortet nicht (Zeitlimit).");
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            throw new SecretStoreException("secret-tool ist nicht verfuegbar.", exception);
        }
    }

    private static async Task<(int Code, string Output)> RunProcessAsync(Process process, string? input, CancellationToken token)
    {
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(token);
            var error = process.StandardError.ReadToEndAsync(token);
            await process.StandardInput.WriteAsync((input ?? string.Empty).AsMemory(), token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(token);
            return (await error).Length > 0 && process.ExitCode != 0
                ? throw new SecretStoreException("secret-tool: Dienst nicht erreichbar.")
                : (process.ExitCode, await output);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
