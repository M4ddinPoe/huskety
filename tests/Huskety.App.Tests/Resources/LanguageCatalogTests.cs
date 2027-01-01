using System.Globalization;
using Huskety.App.Resources;

namespace Huskety.App.Tests.Resources;

public sealed class LanguageCatalogTests : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;
    private readonly CultureInfo? _previousDefault = CultureInfo.DefaultThreadCurrentUICulture;

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previous;
        CultureInfo.DefaultThreadCurrentUICulture = _previousDefault;
    }

    [Fact]
    public void Available_JedeSprachdatei_StehtInDerListe()
    {
        var files = ResourceFiles.All()
            .Select(path => Path.GetFileNameWithoutExtension(path).Split('.'))
            .Select(parts => parts.Length == 1 ? "en" : parts[1])
            .Order(StringComparer.Ordinal);

        Assert.Equal(files, LanguageCatalog.Available());
    }

    [Theory]
    [InlineData("da", "I dag")]
    [InlineData("de", "Heute")]
    [InlineData("en", "Today")]
    [InlineData("es", "Hoy")]
    [InlineData("fr", "Aujourd’hui")]
    [InlineData("it", "Oggi")]
    [InlineData("nb", "I dag")]
    [InlineData("no", "I dag")]
    [InlineData("nn", "I dag")]
    public void Apply_JedeSprache_LiefertIhreTexte(string code, string today)
    {
        LanguageCatalog.Apply(code);

        Assert.Equal(today, Strings.TodayTitle);
    }

    [Theory]
    [InlineData("no", "nb")]
    [InlineData("nn", "nb")]
    [InlineData("nn-NO", "nb")]
    [InlineData("nb-NO", "nb-NO")]
    [InlineData("es-MX", "es-MX")]
    public void WithTexts_Systemsprache_FuehrtNorwegischAufBokmalZurueck(string system, string expected) =>
        Assert.Equal(expected, LanguageCatalog.WithTexts(CultureInfo.GetCultureInfo(system)).Name);

    [Theory]
    [InlineData("da", "Dansk")]
    [InlineData("es", "Español")]
    [InlineData("fr", "Français")]
    [InlineData("it", "Italiano")]
    [InlineData("nb", "Norsk bokmål")]
    public void DisplayName_NeueSprachen_StehenInIhrerEigenenSprache(string code, string name) =>
        Assert.Equal(name, LanguageCatalog.DisplayName(code));
}
