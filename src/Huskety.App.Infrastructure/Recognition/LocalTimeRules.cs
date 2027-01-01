using System.Globalization;
using System.Text.RegularExpressions;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Uhrzeiten der weiteren Sprachen: "a las 9", "9h30", "alle 9 di sera", "kl. 9.30". Ergaenzt <see cref="TimeRules"/>.</summary>
internal sealed class LocalTimeRules
{
    private readonly Regex _time;

    public LocalTimeRules(ClockWords words)
    {
        var afterWord = words.AtIsEnough ? $@"(?:{words.At})\s*(?<h>\d{{1,2}})(?:[:.](?<m>\d{{2}}))?(?:\s?h)?|" : string.Empty;
        var dayPart = $"{words.Afternoon}|{words.Night ?? "(?!)"}|{words.Morning}";
        _time = new Regex(
            $@"(?<!\w)(?:{afterWord}(?:(?:{words.At})\s*)?(?<h>\d{{1,2}})(?::(?<m>\d{{2}})(?:\s?h)?|\s?h(?:\s?(?<m>\d{{2}}))?|\s?heures?)|(?<h>\d{{1,2}})(?=\s*(?:{dayPart})))"
                + $@"(?:\s*(?:(?<am>am|a\.m\.)|(?<pm>pm|p\.m\.|{words.Afternoon}|(?<night>{words.Night ?? "(?!)"}))|{words.Morning}))?(?!\w|[:.]\d)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(200));
    }

    public Hit<TimeOnly>? Find(string text) =>
        _time.Matches(text).Select(Build).FirstOrDefault(hit => hit is not null);

    private static Hit<TimeOnly>? Build(Match match)
    {
        var hour = int.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
        var minute = match.Groups["m"].Success ? int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
        if (match.Groups["pm"].Success && hour < 12)
        {
            hour += 12;
        }
        else if ((match.Groups["am"].Success || match.Groups["night"].Success) && hour == 12)
        {
            hour = 0;
        }

        return hour <= 23 && minute <= 59 ? new Hit<TimeOnly>(match.Index, match.Length, new TimeOnly(hour, minute)) : null;
    }
}
