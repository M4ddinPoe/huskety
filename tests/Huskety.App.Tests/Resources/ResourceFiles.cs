using System.Xml.Linq;

namespace Huskety.App.Tests.Resources;

/// <summary>Liest die Strings-Dateien der App direkt aus dem Quellordner.</summary>
internal static class ResourceFiles
{
    public static string Folder { get; } = FindFolder();

    public static IReadOnlyList<string> All() => Directory.GetFiles(Folder, "Strings*.resx");

    public static IReadOnlyDictionary<string, string> Read(string path) =>
        XDocument.Load(path).Root!.Elements("data")
            .ToDictionary(data => (string)data.Attribute("name")!, data => data.Element("value")!.Value);

    private static string FindFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "Huskety.App", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("src/Huskety.App/Resources wurde nicht gefunden.");
    }
}
