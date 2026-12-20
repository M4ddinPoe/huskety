using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Standardort der Datenbank im App-Datenordner des Nutzers. Auf Android ist das der private
/// App-Speicher, der Updates ueberdauert; Koepfe koennen einen eigenen Anbieter registrieren.
/// </summary>
internal sealed class AppDataPathProvider : IDatabasePathProvider
{
    public string DatabasePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Huskety",
        "huskety.db");
}
