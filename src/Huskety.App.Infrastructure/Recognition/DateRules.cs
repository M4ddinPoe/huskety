using System.Globalization;
using System.Text.RegularExpressions;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>
/// Feste Regeln fuer Tage mit den Woertern einer Sprache: heute, morgen, uebermorgen, Wochentage, "in 3 Tagen", "24.12.", "24/12"
/// und "2026-12-24". Wochentage und Daten ohne Jahr bedeuten den naechsten passenden Tag nach bzw. ab heute.
/// </summary>
internal sealed class DateRules
{
    /// <summary>Passt nie; fuer Angaben, die es in einer Sprache nicht gibt.</summary>
    private const string _never = "(?!)";

    private readonly Dictionary<string, int> _relativeDays;
    private readonly Dictionary<string, DayOfWeek> _weekdays;
    private readonly Regex _relative;
    private readonly Regex _inDays;
    private readonly Regex _weekday;
    private readonly Regex _numeric;
    private readonly Regex _iso;

    public DateRules(RecognitionWords words)
    {
        _relativeDays = new(words.RelativeDays, StringComparer.OrdinalIgnoreCase);
        _weekdays = new(words.Weekdays, StringComparer.OrdinalIgnoreCase);
        var on = $@"(?:(?:{words.On})\s+)?";
        _relative = Compile($@"(?<!\w)(?<!\b(?:{words.NotAfter ?? _never})\s)({AnyOf(words.RelativeDays.Keys)})(?!\w)");
        _inDays = Compile($@"(?<!\w)(?:{words.In})\s+(\d{{1,3}})\s+(?:{words.Days}|(?<weeks>{words.Weeks}))(?!\w)");
        _weekday = Compile(
            $@"(?<!\w)(?:(?:(?<next>{words.NextWeek ?? _never})|{words.On}|{words.AfterWeekday ?? _never})\s+)*(?<day>{AnyOf(words.Weekdays.Keys)})"
            + $@"(?:\s+(?:{words.AfterWeekday ?? _never}))?(?!\w)");
        var slash = words.SlashDates ? @"|(?<![./])(?<d>\d{1,2})/(?<m>\d{2})(?:/(?<y>\d{4}))?(?!/)" : string.Empty;
        _numeric = Compile($@"(?<![\w.]){on}(?:(?<d>\d{{1,2}})\.(?<m>\d{{1,2}})\.(?<y>\d{{4}})?{slash})(?!\w)");
        _iso = Compile($@"(?<![\w-]){on}(\d{{4}})-(\d{{2}})-(\d{{2}})(?![\w-])");
    }

    /// <summary>Der am weitesten vorn stehende Treffer aller Regeln oder null.</summary>
    public Hit<DateOnly>? Find(string text, DateOnly today) =>
        new[] { Relative(text, today), InDays(text, today), Weekday(text, today), Numeric(text, today), Iso(text) }
            .OfType<Hit<DateOnly>>()
            .MinBy(hit => hit.Index);

    private static Regex Compile(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    /// <summary>Lange Angaben zuerst, damit "pasado mañana" nicht als "mañana" endet.</summary>
    private static string AnyOf(IEnumerable<string> words) =>
        string.Join('|', words.OrderByDescending(word => word.Length).Select(Regex.Escape));

    private Hit<DateOnly>? Relative(string text, DateOnly today)
    {
        var match = _relative.Match(text);
        return match.Success ? Of(match, today.AddDays(_relativeDays[match.Groups[1].Value])) : null;
    }

    private Hit<DateOnly>? InDays(string text, DateOnly today)
    {
        var match = _inDays.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var count = Number(match.Groups[1]);
        return Of(match, today.AddDays(match.Groups["weeks"].Success ? count * 7 : count));
    }

    private Hit<DateOnly>? Weekday(string text, DateOnly today)
    {
        var match = _weekday.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var target = _weekdays[match.Groups["day"].Value];
        if (match.Groups["next"].Success)
        {
            return Of(match, InNextWeek(today, target));
        }

        var distance = (((int)target - (int)today.DayOfWeek) + 7) % 7;
        return Of(match, today.AddDays(distance == 0 ? 7 : distance));
    }

    /// <summary>"next monday" / "naechsten Montag": der Wochentag in der Kalenderwoche (Montag bis Sonntag) nach der heutigen.</summary>
    private static DateOnly InNextWeek(DateOnly today, DayOfWeek target)
    {
        var sinceMonday = ((int)today.DayOfWeek + 6) % 7;
        var targetOffset = ((int)target + 6) % 7;
        return today.AddDays(7 - sinceMonday + targetOffset);
    }

    private Hit<DateOnly>? Numeric(string text, DateOnly today)
    {
        var match = _numeric.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var year = match.Groups["y"].Success ? Number(match.Groups["y"]) : (int?)null;
        return Resolve(Number(match.Groups["d"]), Number(match.Groups["m"]), year, today) is { } date ? Of(match, date) : null;
    }

    private Hit<DateOnly>? Iso(string text)
    {
        var match = _iso.Match(text);
        return match.Success && Valid(Number(match.Groups[1]), Number(match.Groups[2]), Number(match.Groups[3])) is { } date
            ? Of(match, date)
            : null;
    }

    /// <summary>Ohne Jahr gilt der erste passende Tag ab heute (auch im naechsten Jahr, Schaltjahre eingeschlossen).</summary>
    private static DateOnly? Resolve(int day, int month, int? year, DateOnly today)
    {
        if (year is { } given)
        {
            return Valid(given, month, day);
        }

        for (var candidate = today.Year; candidate <= today.Year + 4; candidate++)
        {
            if (Valid(candidate, month, day) is { } date && date >= today)
            {
                return date;
            }
        }

        return null;
    }

    private static DateOnly? Valid(int year, int month, int day) =>
        year is >= 1 and <= 9999 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static int Number(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

    private static Hit<DateOnly> Of(Match match, DateOnly date) => new(match.Index, match.Length, date);
}
