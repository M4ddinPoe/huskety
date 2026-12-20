using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Huskety.App.Application.Lists;

/// <summary>Vorschlaege fuer Listenfarben (Design "Schneefeld") und Symbole (Lucide-Namen).</summary>
public static partial class ListPalette
{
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
        "Wrench", "Lightbulb", "PawPrint", "Sun", "Calendar", "Inbox", "Folder", "Flag",
    ];

    public static string RandomColor() => Colors[RandomNumberGenerator.GetInt32(Colors.Count)];

    public static bool IsValidColor(string? color) => color is not null && HexColor().IsMatch(color);

    public static bool IsValidIcon(string? icon) => icon is not null && Icons.Contains(icon);

    [GeneratedRegex("^#[0-9A-Fa-f]{6}\\z")]
    private static partial Regex HexColor();
}
