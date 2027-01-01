using System.Text;
using Huskety.App.Application.Lists;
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

    /// <summary>Marke vor einem fremden Schluessel, der wie ein App-Symbol aussieht (<c>ShoppingCart</c>).</summary>
    private const string _foreignPrefix = "~";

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
    /// Pascal-Name der App zu Lucide-Schluessel. Nur die Symbole der App (<c>ListPalette.Icons</c>) werden umgewandelt;
    /// jeder andere Wert (unbekannter Schluessel wie <c>clock3</c>, <c>Clock3</c> oder <c>Foo</c>) geht unveraendert hinaus.
    /// </summary>
    public static string IconName(string icon)
    {
        if (IsMarked(icon))
        {
            return icon[_foreignPrefix.Length..];
        }

        if (!ListPalette.Icons.Contains(icon))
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

    /// <summary>
    /// Nur eine Marke, die <see cref="IconFromName"/> setzt, wird entfernt: davor ein App-Symbol oder eine weitere Marke.
    /// Ein vorher gespeicherter Schluessel wie <c>~foo</c> bleibt so unveraendert.
    /// </summary>
    private static bool IsMarked(string icon)
    {
        if (!icon.StartsWith(_foreignPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = icon[_foreignPrefix.Length..];
        return ListPalette.Icons.Contains(rest) || rest.StartsWith(_foreignPrefix, StringComparison.Ordinal);
    }

    public static string IconFromName(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return TodoList.DefaultIcon;
        }

        // Ein Name der App in Pascal-Schreibweise ist kein Lucide-Schluessel: mit Marke speichern, damit er unbekannt
        // bleibt (Oberflaeche: list-checks) und unveraendert hinausgeht, statt als bekanntes Symbol umgewandelt zu werden.
        if (ListPalette.Icons.Contains(name) || name.StartsWith(_foreignPrefix, StringComparison.Ordinal))
        {
            return _foreignPrefix + name;
        }

        if (name.Any(char.IsUpper))
        {
            return name;
        }

        var parts = name.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var pascal = string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

        // Nur Symbole der App werden umgewandelt; alles andere bleibt unveraendert (verlustfrei).
        return ListPalette.Icons.Contains(pascal) && IconName(pascal) == name ? pascal : name;
    }
}
