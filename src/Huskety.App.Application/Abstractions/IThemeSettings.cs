namespace Huskety.App.Application.Abstractions;

/// <summary>Das gewaehlte Farbthema, pro Geraet gespeichert. Ohne Wahl folgt die App dem System.</summary>
public interface IThemeSettings
{
    ThemeMode Theme { get; }

    void Save(ThemeMode theme);
}
