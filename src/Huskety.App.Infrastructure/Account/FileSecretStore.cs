using System.Text.Json;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Letzter Ausweg ohne System-Speicher: eine Datei, die schon beim Anlegen nur dem Nutzer gehoert (Rechte 600).
/// Die App weist darauf hin, weil das Token hier nicht verschluesselt liegt.
/// </summary>
internal sealed class FileSecretStore(string filePath) : ISecretStore
{
    private readonly object _gate = new();

    public bool IsFileFallback => true;

    public string? Load(string key)
    {
        lock (_gate)
        {
            return ReadAll().GetValueOrDefault(key);
        }
    }

    public void Store(string key, string value)
    {
        lock (_gate)
        {
            var all = ReadAll();
            all[key] = value;
            WriteAll(all);
        }
    }

    public void Remove(string key)
    {
        lock (_gate)
        {
            var all = ReadAll();
            if (all.Remove(key))
            {
                WriteAll(all);
            }
        }
    }

    private Dictionary<string, string> ReadAll()
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(filePath)) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void WriteAll(Dictionary<string, string> all)
    {
        var folder = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using (var stream = new FileStream(filePath, options))
        {
            JsonSerializer.Serialize(stream, all);
        }

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
