using System.Xml.Linq;

namespace Huskety.ArchitectureTests.Styles;

/// <summary>Laedt die XAML-Dateien der gemeinsamen Oberflaeche (src/Huskety.App).</summary>
internal static class XamlFiles
{
    public const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string AppDirectory => RepositoryRoot.Combine("src", "Huskety.App");

    public static string StylesDirectory => Path.Combine(AppDirectory, "Styles");

    public static IEnumerable<string> Views() =>
        Directory.EnumerateFiles(Path.Combine(AppDirectory, "Views"), "*.axaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal);

    public static IEnumerable<string> Styles() =>
        Directory.EnumerateFiles(StylesDirectory, "*.axaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal);

    public static IEnumerable<string> All() =>
        Directory.EnumerateFiles(AppDirectory, "*.axaml", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path))
            .Order(StringComparer.Ordinal);

    public static XDocument Load(string path) => XDocument.Load(path, LoadOptions.SetLineInfo);

    public static string Relative(string path) => Path.GetRelativePath(RepositoryRoot.Path, path).Replace('\\', '/');

    /// <summary>Werte in geschweiften Klammern sind Markup-Erweiterungen; "{}" am Anfang maskiert einen literalen Wert.</summary>
    public static bool IsMarkupExtension(string value) =>
        value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal);

    private static bool IsBuildOutput(string path)
    {
        var relative = Path.GetRelativePath(AppDirectory, path).Replace('\\', '/');
        return relative.StartsWith("bin/", StringComparison.Ordinal) || relative.StartsWith("obj/", StringComparison.Ordinal);
    }
}
