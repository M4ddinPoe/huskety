using System.Text.Json;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Letzter Ausweg ohne System-Speicher: eine Datei, die schon beim Anlegen nur dem Nutzer gehoert (Rechte 600).
/// Die App weist darauf hin, weil das Token hier nicht verschluesselt liegt. Geschrieben wird atomar
/// (temporaere Datei, dann ersetzen); Ein-/Ausgabefehler werden als <see cref="SecretStoreException"/> gemeldet.
/// </summary>
internal sealed class FileSecretStore(string filePath) : ISecretStore, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool IsFileFallback => true;

    public void Dispose() => _gate.Dispose();

    public async Task<string?> LoadAsync(string key)
    {
        await _gate.WaitAsync();
        try
        {
            return (await ReadAllAsync()).GetValueOrDefault(key);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StoreAsync(string key, string value)
    {
        await _gate.WaitAsync();
        try
        {
            var all = await ReadAllAsync();
            all[key] = value;
            await WriteAllAsync(all);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RemoveAsync(string key)
    {
        await _gate.WaitAsync();
        try
        {
            var all = await ReadAllAsync();
            if (all.Remove(key))
            {
                await WriteAllAsync(all);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, string>> ReadAllAsync()
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Nicht still "kein Token" melden: eine unlesbare Datei ist ein Fehler des Speichers.
            throw new SecretStoreException("Die Datei mit den Geheimnissen ist nicht lesbar.", exception);
        }
    }

    private async Task WriteAllAsync(Dictionary<string, string> all)
    {
        var temp = filePath + ".tmp";
        try
        {
            var folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            await using (var stream = new FileStream(temp, CreateOptions()))
            {
                await JsonSerializer.SerializeAsync(stream, all);
                await stream.FlushAsync();
            }

            File.Move(temp, filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SecretStoreException("Die Datei mit den Geheimnissen ist nicht schreibbar.", exception);
        }
    }

    private static FileStreamOptions CreateOptions()
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return options;
    }
}
