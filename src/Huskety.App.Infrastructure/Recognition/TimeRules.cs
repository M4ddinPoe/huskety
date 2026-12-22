using System.Globalization;
using System.Text.RegularExpressions;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Feste Regeln fuer Uhrzeiten: "9 Uhr", "um 9:30", "9.30 Uhr", "9h", "9am", "9:30 pm". "9.30" allein bleibt unerkannt (koennte ein Datum sein).</summary>
internal static class TimeRules
{
    private static readonly Regex _time = new(
        @"(?<!\w)(?:(?:um|at|gegen)\s+)?(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?(?:\s*(?<s>uhr|h|am|pm)|(?<=:\d{2}))(?!\w)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(200));

    public static Hit<TimeOnly>? Find(string text)
    {
        foreach (Match match in _time.Matches(text))
        {
            if (Build(match) is { } time)
            {
                return new Hit<TimeOnly>(match.Index, match.Length, time);
            }
        }

        return null;
    }

    private static TimeOnly? Build(Match match)
    {
        var hour = int.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
        var minute = match.Groups["m"].Success ? int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
        var suffix = match.Groups["s"].Success ? match.Groups["s"].Value.ToUpperInvariant() : string.Empty;
        if (minute > 59)
        {
            return null;
        }

        return suffix is "AM" or "PM" ? TwelveHour(hour, minute, suffix == "PM") : TwentyFourHour(hour, minute);
    }

    private static TimeOnly? TwelveHour(int hour, int minute, bool afternoon) =>
        hour is >= 1 and <= 12 ? new TimeOnly((hour % 12) + (afternoon ? 12 : 0), minute) : null;

    private static TimeOnly? TwentyFourHour(int hour, int minute) =>
        hour <= 23 ? new TimeOnly(hour, minute) : null;
}
