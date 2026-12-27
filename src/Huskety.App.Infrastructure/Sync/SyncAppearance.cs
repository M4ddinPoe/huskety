using System.Text;
using System.Text.RegularExpressions;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Farbe und Symbol einer Liste: die App speichert Hex und Pascal-Namen (<c>ShoppingCart</c>), der Server Schluessel
/// (<c>green</c>) und Lucide-Namen (<c>shopping-cart</c>). Eigene Hex-Farben gehen unveraendert hinaus und kommen so zurueck.
/// </summary>
internal static partial class SyncAppearance
{
    private static readonly (string Key, string Hex)[] _colors =
    [
        ("green", "#2E9E6A"), ("orange", "#E07B39"), ("olive", "#5E9E2F"), ("gray", "#7F91A5"),
        ("blue", "#3B7DD8"), ("violet", "#8A5CD1"), ("teal", "#139A9A"),
    ];

    public static string ColorKey(string hex)
    {
        var known = _colors.FirstOrDefault(color => string.Equals(color.Hex, hex, StringComparison.OrdinalIgnoreCase));
        return known.Key ?? hex;
    }

    /// <summary>Ein unbekannter Schluessel zeigt die Standardfarbe, wie in <c>docs/festlegungen.md</c> vorgesehen.</summary>
    public static string ColorHex(string? key)
    {
        var known = _colors.FirstOrDefault(color => color.Key == key);
        if (known.Hex is not null)
        {
            return known.Hex;
        }

        return key is not null && HexColor().IsMatch(key) ? key : TodoList.DefaultColor;
    }

    public static string IconName(string icon)
    {
        var name = new StringBuilder();
        foreach (var letter in icon)
        {
            if (char.IsUpper(letter) && name.Length > 0)
            {
                name.Append('-');
            }

            name.Append(char.ToLowerInvariant(letter));
        }

        return name.ToString();
    }

    public static string IconFromName(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return TodoList.DefaultIcon;
        }

        var parts = name.Split('-', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}\\z")]
    private static partial Regex HexColor();
}
