using System.Globalization;

namespace Huskety.App.Resources;

/// <summary>
/// Kennt die vorhandenen Sprachen und setzt die aktive. Eine neue Sprache braucht <c>Strings.&lt;kultur&gt;.resx</c> und einen
/// Eintrag in der Liste; an den Ansichten aendert sich nichts.
/// </summary>
public static class LanguageCatalog
{
    /// <summary>Norwegisch gibt es nur als Bokmål. Systeme melden auch "no" und "nn", die .NET nicht auf "nb" zurueckfuehrt.</summary>
    private const string _norwegian = "nb";

    /// <summary>
    /// Feste Liste statt einer Suche nach Satellitendateien: Auf Android stecken sie im Paket und liegen in keinem Ordner.
    /// </summary>
    private static readonly string[] _languages = ["da", "de", "en", "es", "fr", "it", _norwegian];

    /// <summary>Die Systemsprache; beim ersten Zugriff erfasst, bevor <see cref="Apply"/> die Kultur aendert. Datums- und Zahlenformate bleiben unberuehrt.</summary>
    private static readonly CultureInfo _system = CultureInfo.InstalledUICulture;

    /// <summary>Kulturkuerzel aller vorhandenen Sprachen, sortiert, einschliesslich der Standardsprache (Strings.resx, Englisch).</summary>
    public static IReadOnlyList<string> Available() => _languages;

    /// <summary>Name der Sprache in ihrer eigenen Sprache, zum Beispiel "Deutsch" oder "Norsk bokmål".</summary>
    public static string DisplayName(string code)
    {
        var name = CultureInfo.GetCultureInfo(code).NativeName;
        return char.ToUpper(name[0], CultureInfo.InvariantCulture) + name[1..];
    }

    /// <summary>Setzt die Sprache der Oberflaeche; null oder eine unbekannte Wahl bedeutet Systemsprache.</summary>
    public static void Apply(string? code)
    {
        var culture = WithTexts(code is not null && IsCulture(code) ? CultureInfo.GetCultureInfo(code) : _system);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>Die Kultur, deren Texte gelten: jedes Norwegisch wird zu Bokmål, alles andere bleibt unveraendert.</summary>
    internal static CultureInfo WithTexts(CultureInfo culture) =>
        culture.Name.Split('-')[0] is "no" or "nn" ? CultureInfo.GetCultureInfo(_norwegian) : culture;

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
