using System.Globalization;

namespace Huskety.App.Resources;

/// <summary>
/// Findet die vorhandenen Sprachen und setzt die aktive. Eine Sprache ist da, sobald ihre
/// Satellitendatei <c>Strings.&lt;kultur&gt;.resx</c> uebersetzt wurde; an den Ansichten aendert sich nichts.
/// </summary>
public static class LanguageCatalog
{
    private const string _satelliteFile = "Huskety.App.resources.dll";

    /// <summary>Die Systemsprache; beim ersten Zugriff erfasst, bevor <see cref="Apply"/> die Kultur aendert. Datums- und Zahlenformate bleiben unberuehrt.</summary>
    private static readonly CultureInfo _system = CultureInfo.InstalledUICulture;

    /// <summary>Die Standardsprache der Ressourcen (Strings.resx).</summary>
    public static string NeutralLanguage => "en";

    /// <summary>Kulturkuerzel aller vorhandenen Sprachen, sortiert, einschliesslich der Standardsprache.</summary>
    public static IReadOnlyList<string> Available() => Available(AppContext.BaseDirectory);

    public static IReadOnlyList<string> Available(string baseDirectory)
    {
        var codes = Directory.Exists(baseDirectory)
            ? Directory.GetDirectories(baseDirectory)
                .Where(directory => File.Exists(Path.Combine(directory, _satelliteFile)))
                .Select(directory => Path.GetFileName(directory))
                .Where(IsCulture)
            : [];
        return [.. codes.Append(NeutralLanguage).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Name der Sprache in ihrer eigenen Sprache, zum Beispiel "Deutsch" oder "Norsk bokmål".</summary>
    public static string DisplayName(string code)
    {
        var name = CultureInfo.GetCultureInfo(code).NativeName;
        return char.ToUpper(name[0], CultureInfo.InvariantCulture) + name[1..];
    }

    /// <summary>Setzt die Sprache der Oberflaeche; null oder eine unbekannte Wahl bedeutet Systemsprache.</summary>
    public static void Apply(string? code)
    {
        var culture = code is not null && IsCulture(code) ? CultureInfo.GetCultureInfo(code) : _system;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    private static bool IsCulture(string code)
    {
        try
        {
            return CultureInfo.GetCultureInfo(code).Name.Length > 0;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
}
