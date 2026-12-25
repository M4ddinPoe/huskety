using System.Text.Json;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Serveradresse, Name und Ablauf-Markierung als kleine JSON-Datei neben der Datenbank. Enthaelt keine Geheimnisse.
/// Die Datei wird einmal gelesen und dann im Speicher gehalten, damit Zugriffe aus der Oberflaeche keine Ein-/Ausgabe ausloesen.
/// Eine unlesbare Datei gilt als "kein Konto"; Schreibfehler melden <see cref="IOException"/> oder <see cref="UnauthorizedAccessException"/>.
/// </summary>
internal sealed class FileAccountSettings(IDatabasePathProvider paths) : IAccountSettings
{
    private const string _fileName = "account.json";

    private readonly object _gate = new();
    private AccountFile? _cached;

    private string FilePath => Path.Combine(Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty, _fileName);

    public string? ServerAddress => Current().ServerAddress;

    public string? UserName => Current().UserName;

    public bool SessionExpired => Current().SessionExpired;

    public void SaveAccount(string serverAddress, string userName) =>
        Update(current => current with { ServerAddress = serverAddress, UserName = userName });

    public void SetSessionExpired(bool expired) => Update(current => current with { SessionExpired = expired });

    public void Clear()
    {
        lock (_gate)
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }

            _cached = new AccountFile();
        }
    }

    private AccountFile Current()
    {
        lock (_gate)
        {
            return _cached ??= Read();
        }
    }

    private void Update(Func<AccountFile, AccountFile> change)
    {
        lock (_gate)
        {
            var updated = change(_cached ??= Read());
            Write(updated);
            _cached = updated;
        }
    }

    private AccountFile Read()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<AccountFile>(File.ReadAllText(FilePath)) ?? new AccountFile()
                : new AccountFile();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AccountFile();
        }
    }

    private void Write(AccountFile value)
    {
        var folder = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value));
        File.Move(temp, FilePath, overwrite: true);
    }

    private sealed record AccountFile(string? ServerAddress = null, string? UserName = null, bool SessionExpired = false);
}
