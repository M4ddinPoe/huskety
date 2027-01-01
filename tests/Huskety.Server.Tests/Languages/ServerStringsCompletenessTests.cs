using System.Text.RegularExpressions;
using System.Xml.Linq;
using Huskety.Server.Api.Composition;

namespace Huskety.Server.Tests.Languages;

/// <summary>Jede Sprache des Servers hat alle Texte der Verwaltungsseite und der ntfy-Nachrichten.</summary>
public sealed class ServerStringsCompletenessTests
{
    public static TheoryData<string, string> Translations()
    {
        var data = new TheoryData<string, string>();
        foreach (var name in new[] { "AdminStrings", "NtfyStrings" })
        {
            foreach (var language in SecurityComposition.Languages.Skip(1))
            {
                data.Add(name, language);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Uebersetzung_JedeSprache_HatAlleSchluesselUndPlatzhalter(string name, string language)
    {
        var neutral = Read($"{name}.resx");
        var translated = Read($"{name}.{language}.resx");

        Assert.Equal(neutral.Keys.Order(StringComparer.Ordinal), translated.Keys.Order(StringComparer.Ordinal));
        Assert.DoesNotContain(translated.Values, string.IsNullOrWhiteSpace);
        Assert.Empty(neutral.Where(entry => Placeholders(entry.Value) != Placeholders(translated[entry.Key])).Select(entry => entry.Key));
    }

    [Theory]
    [InlineData("AdminStrings")]
    [InlineData("NtfyStrings")]
    public void Languages_JedeSprachdatei_StehtInDerListe(string name)
    {
        var files = Directory.GetFiles(Folder(), $"{name}.*.resx").Select(path => Path.GetFileNameWithoutExtension(path).Split('.')[1]);

        Assert.Equal(SecurityComposition.Languages.Skip(1).Order(StringComparer.Ordinal), files.Order(StringComparer.Ordinal));
    }

    private static string Placeholders(string text) =>
        string.Join(',', Regex.Matches(text, @"\{\d+(:[^}]+)?\}").Select(match => match.Value).Order(StringComparer.Ordinal));

    private static Dictionary<string, string> Read(string file) =>
        XDocument.Load(Path.Combine(Folder(), file)).Root!.Elements("data")
            .ToDictionary(data => (string)data.Attribute("name")!, data => data.Element("value")!.Value);

    private static string Folder()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "src", "Huskety.Server.Api", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("src/Huskety.Server.Api/Resources wurde nicht gefunden.");
    }
}
