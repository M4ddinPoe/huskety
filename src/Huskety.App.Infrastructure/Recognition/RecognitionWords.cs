namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Die Woerter einer Sprache fuer Tage und Uhrzeiten. Mehrteilige Angaben sind Alternativen eines regulaeren Ausdrucks ("am|on").</summary>
internal sealed record RecognitionWords
{
    /// <summary>"heute", "morgen" und aehnliche mit dem Abstand in Tagen.</summary>
    public required IReadOnlyDictionary<string, int> RelativeDays { get; init; }

    public required IReadOnlyDictionary<string, DayOfWeek> Weekdays { get; init; }

    /// <summary>Woerter vor einem Tag, die zum Datum gehoeren ("am Montag"); der Tag ist der naechste passende.</summary>
    public required string On { get; init; }

    /// <summary>Woerter vor einem Wochentag, die ihn in die Folgewoche legen ("naechsten Montag"); null, wenn es sie nicht gibt.</summary>
    public string? NextWeek { get; init; }

    /// <summary>Woerter nach einem Wochentag, die zum Datum gehoeren ("lundi prochain"); null, wenn es sie nicht gibt.</summary>
    public string? AfterWeekday { get; init; }

    /// <summary>Steht eines dieser Woerter davor, ist kein Tag gemeint ("por la mañana" heisst "am Morgen"); null ohne solche Faelle.</summary>
    public string? NotAfter { get; init; }

    public required string In { get; init; }

    public required string Days { get; init; }

    public required string Weeks { get; init; }

    /// <summary>Ob "24/12" Tag und Monat bedeutet.</summary>
    public bool SlashDates { get; init; }

    /// <summary>Uhrzeiten dieser Sprache; null, wenn <see cref="TimeRules"/> genuegt.</summary>
    public ClockWords? Clock { get; init; }
}
