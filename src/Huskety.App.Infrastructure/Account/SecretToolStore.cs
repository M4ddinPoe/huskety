using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Linux Secret Service (GNOME Keyring, KWallet) ueber das Werkzeug <c>secret-tool</c>. Das Geheimnis geht
/// ueber die Standardeingabe, nie ueber die Kommandozeile. Fehlt das Werkzeug oder der Dienst: <see cref="SecretStoreException"/>.
/// </summary>
internal sealed class SecretToolStore : ISecretStore
{
    private const string _service = "huskety";

    public bool IsFileFallback => false;

    public string? Load(string key)
    {
        var (code, output) = Run(["lookup", "service", _service, "key", key], null);
        return code == 0 && output.Length > 0 ? output : null;
    }

    public void Store(string key, string value)
    {
        var (code, _) = Run(["store", "--label=Huskety", "service", _service, "key", key], value);
        if (code != 0)
        {
            throw new SecretStoreException("secret-tool konnte das Geheimnis nicht speichern.");
        }
    }

    public void Remove(string key) => Run(["clear", "service", _service, "key", key], null);

    private static (int Code, string Output) Run(string[] arguments, string? input)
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
            process.StandardInput.Write(input ?? string.Empty);
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            return error.Length > 0 && process.ExitCode != 0 ? throw new SecretStoreException("secret-tool: Dienst nicht erreichbar.") : (process.ExitCode, output);
        }
        catch (Win32Exception exception)
        {
            throw new SecretStoreException("secret-tool ist nicht installiert.", exception);
        }
    }
}
