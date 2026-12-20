using System.Globalization;
using System.Resources;

namespace Huskety.App.Resources;

/// <summary>Zugriff auf die Texte der Oberflaeche (Deutsch und Englisch, je nach Systemsprache).</summary>
public static class Strings
{
    private static readonly ResourceManager _manager = new("Huskety.App.Resources.Strings", typeof(Strings).Assembly);

    public static string AppTitle => Get(nameof(AppTitle));

    public static string EmptyStateText => Get(nameof(EmptyStateText));

    private static string Get(string name) =>
        _manager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
