using System.Globalization;
using System.Text.RegularExpressions;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Tasks;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>
/// Erkennt Tag und Uhrzeit im Titel ("Morgen 9 Uhr Zahnarzt" ergibt "Zahnarzt", morgen, 9:00).
/// Die Woerter richten sich nach der Sprache der App, siehe <see cref="RecognitionRules"/>. Eine Uhrzeit ohne Tag wird nicht erkannt; bleibt kein Titel uebrig, gibt es keine Erkennung.
/// </summary>
internal sealed class DateRecognizer(TimeProvider time) : IDateRecognizer
{
    private static readonly char[] _edge = [' ', ',', ';', ':', '-'];

    private static readonly Regex _prefix = new(
        @"(?<!\w)(?:am|on)\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    public DateRecognition? Recognize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var rules = RecognitionRules.For(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        var clock = rules.FindTime(text);
        var day = rules.FindDay(clock is null ? text : Mask(text, clock.Index, clock.Length), today);
        if (day is null)
        {
            return null;
        }

        var title = Remove(text, day.Index, day.Length, clock);
        return title.Length == 0 ? null : new DateRecognition(title, day.Value, clock?.Value);
    }

    /// <summary>
    /// Blendet die Uhrzeit aus, damit z. B. das "am" in "9 am Montag" nicht zum Datum gezaehlt wird. Positionen bleiben gleich.
    /// Statt Leerzeichen dient ein Steuerzeichen, damit kein Datumstreffer ueber die Uhrzeit hinweg ("am 9:30 Montag") laufen kann.
    /// </summary>
    private static string Mask(string text, int index, int length) =>
        string.Concat(text.AsSpan(0, index), new string('\u0001', length), text.AsSpan(index + length));

    /// <summary>Beginn eines unmittelbar vor der Uhrzeit stehenden "am"/"on", das zum Tag dahinter gehoert ("am 9:30 Montag").</summary>
    private static int PrefixStart(string text, int index)
    {
        var match = _prefix.Match(text[..index]);
        return match.Success ? match.Index : index;
    }

    /// <summary>Uhrzeit (samt Praefix ab <paramref name="clockStart"/>) und Tag stehen nur durch Leerraum getrennt nebeneinander.</summary>
    private static bool IsAdjacent(string text, Hit<TimeOnly> clock, int clockStart, (int Index, int Length) day)
    {
        var clockEnd = clock.Index + clock.Length;
        if (clockEnd <= day.Index)
        {
            return IsSeparator(text[clockEnd..day.Index]);
        }

        var dayEnd = day.Index + day.Length;
        return dayEnd <= clockStart && IsSeparator(text[dayEnd..clockStart]);
    }

    /// <summary>Nur Leerraum und Satzzeichen ("9:30, Montag").</summary>
    private static bool IsSeparator(string gap) => gap.Trim(_edge).Length == 0;

    /// <summary>Ende der Uhrzeit samt direkt folgender Trennzeichen, damit kein einzelnes Komma uebrig bleibt.</summary>
    private static int CutEnd(string text, Hit<TimeOnly> clock)
    {
        var end = clock.Index + clock.Length;
        while (end < text.Length && Array.IndexOf(_edge, text[end]) >= 0)
        {
            end++;
        }

        return end;
    }

    private static string Remove(string text, int dayIndex, int dayLength, Hit<TimeOnly>? clock)
    {
        var cuts = new List<(int Index, int Length)> { (dayIndex, dayLength) };
        if (clock is not null)
        {
            var prefixed = PrefixStart(text, clock.Index);
            var adjacent = IsAdjacent(text, clock, prefixed, (dayIndex, dayLength));
            var start = adjacent ? prefixed : clock.Index;
            var end = adjacent ? CutEnd(text, clock) : clock.Index + clock.Length;
            cuts.Add((start, end - start));
        }

        var rest = text;
        foreach (var (index, length) in cuts.OrderByDescending(cut => cut.Index))
        {
            rest = rest.Remove(index, length);
        }

        return string.Join(' ', rest.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim(_edge);
    }
}
