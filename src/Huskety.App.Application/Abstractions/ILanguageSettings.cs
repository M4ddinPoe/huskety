namespace Huskety.App.Application.Abstractions;

/// <summary>Die gewaehlte Sprache der Oberflaeche, pro Geraet gespeichert. Ohne Wahl gilt die Systemsprache.</summary>
public interface ILanguageSettings
{
    /// <summary>Kulturkuerzel der Wahl (zum Beispiel "de"); null heisst Systemsprache.</summary>
    string? Language { get; }

    /// <summary>Speichert die Wahl; null oder leer setzt sie auf die Systemsprache zurueck.</summary>
    void Save(string? language);
}
