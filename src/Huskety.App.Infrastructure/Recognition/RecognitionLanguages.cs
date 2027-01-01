namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Woerter je Sprache. Deutsch und Englisch gelten immer, die anderen nur, wenn die App diese Sprache zeigt.</summary>
internal static class RecognitionLanguages
{
    private const string _bareMorgen = "morgen";

    public static RecognitionWords GermanAndEnglish { get; } = new()
    {
        RelativeDays = new Dictionary<string, int>
        {
            ["heute"] = 0,
            ["today"] = 0,
            [_bareMorgen] = 1,
            ["tomorrow"] = 1,
            ["übermorgen"] = 2,
            ["uebermorgen"] = 2,
            ["day after tomorrow"] = 2,
        },
        Weekdays = Week(
            "montag|monday", "dienstag|tuesday", "mittwoch|wednesday", "donnerstag|thursday", "freitag|friday",
            "samstag|sonnabend|saturday", "sonntag|sunday"),
        On = "am|on",
        NextWeek = "next|nächsten|naechsten",
        In = "in",
        Days = "tage|tagen|tag|days|day",
        Weeks = "wochen|woche|weeks|week",
    };

    /// <summary>Auf Daenisch und Norwegisch heisst "morgen" allein "Morgen" als Tageszeit; morgen ist "i morgen".</summary>
    public static RecognitionWords GermanAndEnglishWithoutMorgen { get; } = GermanAndEnglish with
    {
        RelativeDays = GermanAndEnglish.RelativeDays.Where(word => word.Key != _bareMorgen).ToDictionary(),
    };

    public static RecognitionWords Spanish { get; } = new()
    {
        RelativeDays = new Dictionary<string, int> { ["hoy"] = 0, ["mañana"] = 1, ["pasado mañana"] = 2 },
        Weekdays = Week("lunes", "martes", "miércoles|miercoles", "jueves", "viernes", "sábado|sabado", "domingo"),
        On = "el próximo|el proximo|próximo|proximo|este|el",
        AfterWeekday = "próximo|proximo|que viene",
        NotAfter = "la|una|esta|cada",
        In = "en|dentro de",
        Days = "días|dias|día|dia",
        Weeks = "semanas|semana",
        SlashDates = true,
        Clock = new()
        {
            At = "a las|a la|sobre las",
            Morning = "de la mañana",
            Afternoon = "de la tarde",
            Night = "de la noche",
        },
    };

    public static RecognitionWords French { get; } = new()
    {
        RelativeDays = new Dictionary<string, int>
        {
            ["aujourd'hui"] = 0,
            ["aujourd’hui"] = 0,
            ["demain"] = 1,
            ["après-demain"] = 2,
            ["apres-demain"] = 2,
        },
        Weekdays = Week("lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche"),
        On = "le|ce",
        AfterWeekday = "prochain",
        In = "dans",
        Days = "jours|jour",
        Weeks = "semaines|semaine",
        SlashDates = true,
        Clock = new()
        {
            At = "à|vers",
            AtIsEnough = false,
            Morning = "du matin",
            Afternoon = "du soir|de l['’]après-midi",
        },
    };

    public static RecognitionWords Italian { get; } = new()
    {
        RelativeDays = new Dictionary<string, int> { ["oggi"] = 0, ["domani"] = 1, ["dopodomani"] = 2, ["dopo domani"] = 2 },
        Weekdays = Week(
            "lunedì|lunedi", "martedì|martedi", "mercoledì|mercoledi", "giovedì|giovedi", "venerdì|venerdi", "sabato", "domenica"),
        On = "il prossimo|la prossima|prossimo|prossima|questo|questa|il|la",
        AfterWeekday = "prossimo|prossima",
        In = "tra|fra",
        Days = "giorni|giorno",
        Weeks = "settimane|settimana",
        SlashDates = true,
        Clock = new()
        {
            At = "alle ore|alle|all['’]|ore|verso le",
            Morning = "di mattina|del mattino",
            Afternoon = "di sera|di pomeriggio|del pomeriggio",
        },
    };

    public static RecognitionWords Danish { get; } = new()
    {
        RelativeDays = new Dictionary<string, int>
        {
            ["i dag"] = 0,
            ["idag"] = 0,
            ["i morgen"] = 1,
            ["imorgen"] = 1,
            ["i overmorgen"] = 2,
            ["overmorgen"] = 2,
        },
        Weekdays = Week("mandag", "tirsdag", "onsdag", "torsdag", "fredag", "lørdag", "søndag"),
        On = @"på|den|d\.",
        NextWeek = "næste",
        In = "om",
        Days = "dage|dag",
        Weeks = "uger|uge",
        Clock = new()
        {
            At = @"kl\.|kl|klokken",
            Morning = "om morgenen|om formiddagen",
            Afternoon = "om eftermiddagen|om aftenen",
        },
    };

    public static RecognitionWords Norwegian { get; } = Danish with
    {
        On = "på|den",
        NextWeek = "neste",
        Days = "dager|dag",
        Weeks = "uker|uke",
        Clock = new()
        {
            At = @"kl\.|kl|klokken|klokka",
            Morning = "om morgenen|om formiddagen",
            Afternoon = "om ettermiddagen|om kvelden",
        },
    };

    /// <summary>Sieben Angaben von Montag bis Sonntag, mehrere Schreibweisen durch "|" getrennt.</summary>
    private static Dictionary<string, DayOfWeek> Week(params string[] fromMonday) =>
        fromMonday
            .SelectMany((names, index) => names.Split('|').Select(name => (name, day: (DayOfWeek)((index + 1) % 7))))
            .ToDictionary(entry => entry.name, entry => entry.day);
}
