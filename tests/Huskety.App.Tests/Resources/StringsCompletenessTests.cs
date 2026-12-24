using System.Reflection;
using System.Text.RegularExpressions;
using Huskety.App.Resources;

namespace Huskety.App.Tests.Resources;

public sealed class StringsCompletenessTests
{
    private static readonly string _neutral = Path.Combine(ResourceFiles.Folder, "Strings.resx");

    public static TheoryData<string> Translations() =>
        [.. ResourceFiles.All().Where(path => path != _neutral)];

    [Theory]
    [MemberData(nameof(Translations))]
    public void Uebersetzung_JedeSprachdatei_HatAlleSchluesselDerStandardsprache(string path)
    {
        var expected = ResourceFiles.Read(_neutral).Keys;

        var actual = ResourceFiles.Read(path).Keys;

        Assert.Empty(expected.Except(actual));
        Assert.Empty(actual.Except(expected));
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Uebersetzung_JedeSprachdatei_NutztDieselbenPlatzhalter(string path)
    {
        var neutral = ResourceFiles.Read(_neutral);

        var differing = ResourceFiles.Read(path)
            .Where(entry => neutral.TryGetValue(entry.Key, out var text) && Placeholders(text) != Placeholders(entry.Value))
            .Select(entry => entry.Key);

        Assert.Empty(differing);
    }

    [Fact]
    public void Strings_JedeEigenschaft_HatEinenEintragInDerStandardsprache()
    {
        var keys = ResourceFiles.Read(_neutral).Keys;
        var properties = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(property => property.Name);

        Assert.Empty(properties.Except(keys));
    }

    private static string Placeholders(string text) =>
        string.Join(',', Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).Order());
}
