using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Huskety.App.Application.Lists;

/// <summary>Vorschlaege fuer Listenfarben (Design "Schneefeld") und Symbole (Lucide-Namen).</summary>
public static partial class ListPalette
{
    // Ab dieser Helligkeit ist das dunkle Symbol (#16263D) kontrastreicher als Weiss.
    private const double _darkIconThreshold = 0.22;

    /// <summary>Listenfarben aus dem Design; die Auswahl ist darauf nicht beschraenkt, jede Hex-Farbe ist erlaubt.</summary>
    public static IReadOnlyList<string> Colors { get; } =
    [
        "#2E9E6A", "#E07B39", "#5E9E2F", "#7F91A5", "#3B7DD8", "#8A5CD1", "#139A9A",
    ];

    /// <summary>Symbole zur Auswahl, als Namen der Lucide-Icons.</summary>
    public static IReadOnlyList<string> Icons { get; } =
    [
        "List", "House", "ShoppingCart", "Briefcase", "Star", "Heart", "Plane", "Book",
        "Dumbbell", "Gift", "Camera", "Palette", "Utensils", "Car", "GraduationCap", "Wallet",
        "Wrench", "Lightbulb", "PawPrint", "Sun", "Calendar", "Inbox", "Folder", "Flag", "Leaf",
    ];

    public static string RandomColor() => Colors[RandomNumberGenerator.GetInt32(Colors.Count)];

    public static bool IsValidColor([NotNullWhen(true)] string? color) => color is not null && HexColor().IsMatch(color);

    /// <summary>Anzeigefarbe: ein vom Server uebernommener unbekannter Farbschluessel wird gespeichert, aber als Grau gezeigt.</summary>
    public static string DisplayColor(string color) => IsValidColor(color) ? color : Colors[3];

    public static bool IsValidIcon(string? icon) => icon is not null && Icons.Contains(icon);

    /// <summary>
    /// True, wenn auf dieser Hintergrundfarbe ein dunkles Symbol besser lesbar ist als ein weisses.
    /// Auf den Listenfarben des Designs ist das Symbol immer weiss (docs/design/README.md).
    /// </summary>
    public static bool PrefersDarkIcon(string? color)
    {
        if (!IsValidColor(color) || Colors.Contains(color, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        var luminance = (0.2126 * Linear(color[1..3])) + (0.7152 * Linear(color[3..5])) + (0.0722 * Linear(color[5..7]));
        return luminance > _darkIconThreshold;
    }

    private static double Linear(string hex)
    {
        var channel = Convert.ToInt32(hex, 16) / 255.0;
        return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}\\z")]
    private static partial Regex HexColor();
}
