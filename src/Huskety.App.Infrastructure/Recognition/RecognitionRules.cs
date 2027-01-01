using System.Collections.Concurrent;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>
/// Die Regeln fuer eine Sprache der App: immer Deutsch und Englisch, dazu die Woerter der gewaehlten Sprache. So aendert eine weitere
/// Sprache nichts an der Erkennung in den anderen.
/// </summary>
internal sealed class RecognitionRules
{
    private static readonly ConcurrentDictionary<string, RecognitionRules> _byLanguage = new();

    private readonly DateRules[] _dates;
    private readonly LocalTimeRules? _times;

    private RecognitionRules(RecognitionWords common, RecognitionWords? local)
    {
        _dates = local is null ? [new DateRules(common)] : [new DateRules(common), new DateRules(local)];
        _times = local?.Clock is { } clock ? new LocalTimeRules(clock) : null;
    }

    /// <summary>Die Regeln zum zweistelligen Sprachkuerzel; ohne eigene Woerter gelten Deutsch und Englisch.</summary>
    public static RecognitionRules For(string language) => _byLanguage.GetOrAdd(language, Create);

    public Hit<DateOnly>? FindDay(string text, DateOnly today) => First(_dates.Select(rules => rules.Find(text, today)));

    public Hit<TimeOnly>? FindTime(string text) => First([TimeRules.Find(text), _times?.Find(text)]);

    private static RecognitionRules Create(string language) => language switch
    {
        "es" => new(RecognitionLanguages.GermanAndEnglish, RecognitionLanguages.Spanish),
        "fr" => new(RecognitionLanguages.GermanAndEnglish, RecognitionLanguages.French),
        "it" => new(RecognitionLanguages.GermanAndEnglish, RecognitionLanguages.Italian),
        "da" => new(RecognitionLanguages.GermanAndEnglishWithoutMorgen, RecognitionLanguages.Danish),
        "nb" => new(RecognitionLanguages.GermanAndEnglishWithoutMorgen, RecognitionLanguages.Norwegian),
        _ => new(RecognitionLanguages.GermanAndEnglish, null),
    };

    /// <summary>Der vorderste Treffer; beginnen zwei gleich, der laengere ("9:30 du soir" statt "9:30").</summary>
    private static Hit<T>? First<T>(IEnumerable<Hit<T>?> hits) =>
        hits.OfType<Hit<T>>().OrderBy(hit => hit.Index).ThenByDescending(hit => hit.Length).FirstOrDefault();
}
