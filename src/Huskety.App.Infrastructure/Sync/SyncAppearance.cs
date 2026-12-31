using System.Text;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Farbe und Symbol einer Liste: die App speichert Hex und Pascal-Namen (<c>ShoppingCart</c>), der Server Schluessel
/// (<c>green</c>) und Lucide-Namen (<c>shopping-cart</c>). Eigene Hex-Farben gehen unveraendert hinaus und kommen so zurueck.
/// </summary>
internal static class SyncAppearance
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

    /// <summary>
    /// Ein unbekannter Schluessel wird unveraendert behalten und weiter synchronisiert (<c>docs/festlegungen.md</c>);
    /// die Oberflaeche zeigt dafuer Grau (<c>ListPalette.DisplayColor</c>). Nur <c>null</c> ergibt die Standardfarbe.
    /// </summary>
    public static string ColorHex(string? key)
    {
        var known = _colors.FirstOrDefault(color => color.Key == key);
        return known.Hex ?? key ?? TodoList.DefaultColor;
    }

    /// <summary>
    /// Pascal-Name der App zu Lucide-Schluessel. Ein Wert, der kein Pascal-Name ist (unbekannter Schluessel wie <c>clock3</c>
    /// aus einer Datei oder vom Server), geht unveraendert hinaus.
    /// </summary>
    public static string IconName(string icon)
    {
        if (!IsPascalName(icon))
        {
            return icon;
        }

        var name = new StringBuilder();
        var previous = '-';
        var beforePrevious = '-';
        foreach (var letter in icon)
        {
            // Eine Ziffer nach einem Buchstaben beginnt ein Wort (clock-3), ausser sie gehoert zu "3x3".
            var digitStartsWord = char.IsDigit(letter) && char.IsLetter(previous) && !char.IsDigit(beforePrevious);
            if ((char.IsUpper(letter) || digitStartsWord) && name.Length > 0)
            {
                name.Append('-');
            }

            name.Append(char.ToLowerInvariant(letter));
            beforePrevious = previous;
            previous = letter;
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
        var pascal = string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

        // Nur uebernehmen, was beim Export denselben Schluessel ergibt; alles andere bleibt unveraendert (verlustfrei).
        return IconName(pascal) == name ? pascal : name;
    }

    private static bool IsPascalName(string icon) =>
        icon.Length > 0 && char.IsUpper(icon[0]) && icon.All(char.IsLetterOrDigit);
}
