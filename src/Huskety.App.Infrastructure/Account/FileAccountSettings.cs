using System.Text.Json;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Serveradresse, Name und Ablauf-Markierung als kleine JSON-Datei neben der Datenbank. Enthaelt keine Geheimnisse.</summary>
internal sealed class FileAccountSettings(IDatabasePathProvider paths) : IAccountSettings
{
    private const string _fileName = "account.json";

    private string FilePath => Path.Combine(Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty, _fileName);

    public string? ServerAddress => Read().ServerAddress;

    public string? UserName => Read().UserName;

    public bool SessionExpired => Read().SessionExpired;

    public void SaveAccount(string serverAddress, string userName) =>
        Write(Read() with { ServerAddress = serverAddress, UserName = userName });

    public void SetSessionExpired(bool expired) => Write(Read() with { SessionExpired = expired });

    public void Clear()
    {
        if (File.Exists(FilePath))
        {
            File.Delete(FilePath);
        }
    }

    private AccountFile Read()
    {
        if (!File.Exists(FilePath))
        {
            return new AccountFile();
        }

        try
        {
            return JsonSerializer.Deserialize<AccountFile>(File.ReadAllText(FilePath)) ?? new AccountFile();
        }
        catch (JsonException)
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

        File.WriteAllText(FilePath, JsonSerializer.Serialize(value));
    }

    private sealed record AccountFile(string? ServerAddress = null, string? UserName = null, bool SessionExpired = false);
}
