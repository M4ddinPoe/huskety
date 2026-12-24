using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Legt die Sprachwahl als kleine Textdatei neben die Datenbank (nur lokal, nicht synchronisiert).</summary>
internal sealed class FileLanguageSettings(IDatabasePathProvider paths) : ILanguageSettings
{
    private const string _fileName = "language.txt";

    private string FilePath => Path.Combine(Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty, _fileName);

    public string? Language
    {
        get
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            var text = File.ReadAllText(FilePath).Trim();
            return text.Length == 0 ? null : text;
        }
    }

    public void Save(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            File.Delete(FilePath);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? string.Empty);
        File.WriteAllText(FilePath, language.Trim());
    }
}
