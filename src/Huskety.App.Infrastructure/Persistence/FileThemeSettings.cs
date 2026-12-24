using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Legt die Themenwahl als kleine Textdatei neben die Datenbank (nur lokal, nicht synchronisiert).</summary>
internal sealed class FileThemeSettings(IDatabasePathProvider paths) : IThemeSettings
{
    private const string _fileName = "theme.txt";

    private string FilePath => Path.Combine(Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty, _fileName);

    public ThemeMode Theme
    {
        get
        {
            if (!File.Exists(FilePath))
            {
                return ThemeMode.System;
            }

            return Enum.TryParse<ThemeMode>(File.ReadAllText(FilePath).Trim(), true, out var theme)
                && Enum.IsDefined(theme)
                ? theme
                : ThemeMode.System;
        }
    }

    public void Save(ThemeMode theme)
    {
        if (theme == ThemeMode.System)
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }

            return;
        }

        var folder = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(FilePath, theme.ToString());
    }
}
