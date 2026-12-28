using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Huskety.ArchitectureTests.Styles;

/// <summary>XAML-Regeln aus CLAUDE.md (Abschnitt UI-Styles) fuer die Views und Styles in src/Huskety.App.</summary>
public sealed partial class XamlStyleRulesTests
{
    private const string _colorsFile = "Colors.axaml";

    /// <summary>Views ohne x:DataType, jeweils mit Begruendung. Neue Eintraege nur, wenn die View keine Bindings hat.</summary>
    private static readonly Dictionary<string, string> _viewsWithoutDataType = new(StringComparer.Ordinal)
    {
        ["LogoView.axaml"] = "Reine Grafik (Pfade mit Style-Klassen) ohne Bindings und ohne DataContext.",
    };

    private static readonly HashSet<string> _brushAndFontProperties = new(StringComparer.Ordinal)
    {
        "Foreground", "Background", "BorderBrush", "Fill", "Stroke", "Color", "OpacityMask",
        "CaretBrush", "SelectionBrush", "SelectionForegroundBrush",
        "FontSize", "FontWeight", "FontFamily", "FontStyle", "FontStretch", "LetterSpacing",
    };

    private static readonly HashSet<string> _textProperties = new(StringComparer.Ordinal)
    {
        "Text", "Content", "Title", "Header", "Watermark", "PlaceholderText", "Description",
        "ToolTip.Tip", "AutomationProperties.Name", "AutomationProperties.HelpText",
    };

    [GeneratedRegex(@"#[0-9A-Fa-f]{3,8}\b")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"\{(?:Dynamic|Static)Resource\s+(?:ResourceKey\s*=\s*)?(?<key>[^\s,}]+)")]
    private static partial Regex ResourceReference();

    private static string Where(string path, XObject node) =>
        $"{XamlFiles.Relative(path)}:{((IXmlLineInfo)node).LineNumber}";

    private static string PropertyName(string name) => name[(name.LastIndexOf('.') + 1)..];

    private static IEnumerable<(string Path, XAttribute Attribute)> ViewAttributes() =>
        XamlFiles.Views().SelectMany(path => XamlFiles.Load(path).Descendants().Attributes().Select(attribute => (path, attribute)));

    private static IEnumerable<(string Path, XElement Element)> ViewElements() =>
        XamlFiles.Views().SelectMany(path => XamlFiles.Load(path).Descendants().Select(element => (path, element)));

    [Fact]
    public void Xaml_AusserhalbVonColors_EnthaeltKeineHexFarben()
    {
        var violations = XamlFiles.All()
            .Where(path => Path.GetFileName(path) != _colorsFile)
            .SelectMany(path => XamlFiles.Load(path).DescendantNodes()
                .SelectMany(node => node switch
                {
                    XElement element => element.Attributes().Select(attribute => (Node: (XObject)attribute, attribute.Value)),
                    XText text => [(Node: (XObject)text, text.Value)],
                    _ => [],
                })
                .Where(item => HexColor().IsMatch(item.Value))
                .Select(item => $"{Where(path, item.Node)} {item.Value.Trim()}"));

        Assert.Empty(violations);
    }

    [Fact]
    public void Views_SetzenKeineLiteralenBrushOderFontWerte()
    {
        var literalAttributes = ViewAttributes()
            .Where(item => _brushAndFontProperties.Contains(PropertyName(item.Attribute.Name.LocalName)))
            .Where(item => !XamlFiles.IsMarkupExtension(item.Attribute.Value))
            .Select(item => $"{Where(item.Path, item.Attribute)} {item.Attribute.Name.LocalName}=\"{item.Attribute.Value}\"");
        var propertyElements = ViewElements()
            .Where(item => item.Element.Name.LocalName.Contains('.', StringComparison.Ordinal))
            .Where(item => _brushAndFontProperties.Contains(PropertyName(item.Element.Name.LocalName)))
            .Select(item => $"{Where(item.Path, item.Element)} <{item.Element.Name.LocalName}>");

        Assert.Empty(literalAttributes.Concat(propertyElements));
    }

    [Fact]
    public void Views_EnthaltenKeineStyles()
    {
        var violations = ViewElements()
            .Where(item => item.Element.Name.LocalName is "Style" or "Styles" || item.Element.Name.LocalName.EndsWith(".Styles", StringComparison.Ordinal))
            .Select(item => $"{Where(item.Path, item.Element)} <{item.Element.Name.LocalName}>");

        Assert.Empty(violations);
    }

    [Fact]
    public void Views_EnthaltenKeineLiteralenTexte()
    {
        var attributes = ViewAttributes()
            .Where(item => item.Attribute.Name.Namespace == XNamespace.None)
            .Where(item => _textProperties.Contains(item.Attribute.Name.LocalName))
            .Where(item => !string.IsNullOrWhiteSpace(item.Attribute.Value) && !XamlFiles.IsMarkupExtension(item.Attribute.Value))
            .Select(item => $"{Where(item.Path, item.Attribute)} {item.Attribute.Name.LocalName}=\"{item.Attribute.Value}\"");
        var textNodes = XamlFiles.Views()
            .SelectMany(path => XamlFiles.Load(path).DescendantNodes().OfType<XText>()
                .Where(text => !string.IsNullOrWhiteSpace(text.Value) && !XamlFiles.IsMarkupExtension(text.Value.Trim()))
                .Select(text => $"{Where(path, text)} \"{text.Value.Trim()}\""));

        Assert.Empty(attributes.Concat(textNodes));
    }

    [Fact]
    public void Views_DeklarierenXDataType()
    {
        var violations = XamlFiles.Views()
            .Where(path => !_viewsWithoutDataType.ContainsKey(Path.GetFileName(path)))
            .Where(path => XamlFiles.Load(path).Root?.Attribute(XName.Get("DataType", XamlFiles.XamlNamespace)) is null)
            .Select(XamlFiles.Relative);

        Assert.Empty(violations);
    }

    [Fact]
    public void ViewsOhneXDataType_Ausnahmen_HabenKeineBindings()
    {
        var violations = XamlFiles.Views()
            .Where(path => _viewsWithoutDataType.ContainsKey(Path.GetFileName(path)))
            .Where(path => File.ReadAllText(path).Contains("{Binding", StringComparison.Ordinal))
            .Select(XamlFiles.Relative);

        Assert.Empty(violations);
    }

    [Fact]
    public void Ressourcen_JedeReferenz_IstInStylesDefiniert()
    {
        var defined = XamlFiles.Styles()
            .SelectMany(path => XamlFiles.Load(path).Descendants().Attributes(XName.Get("Key", XamlFiles.XamlNamespace)))
            .Select(attribute => attribute.Value)
            .ToHashSet(StringComparer.Ordinal);

        var undefined = XamlFiles.All()
            .SelectMany(path => XamlFiles.Load(path).Descendants().Attributes()
                .SelectMany(attribute => ResourceReference().Matches(attribute.Value)
                    .Select(match => (Node: attribute, Key: match.Groups["key"].Value)))
                .Where(item => !defined.Contains(item.Key))
                .Select(item => $"{Where(path, item.Node)} {item.Key}"));

        Assert.Empty(undefined);
    }
}
