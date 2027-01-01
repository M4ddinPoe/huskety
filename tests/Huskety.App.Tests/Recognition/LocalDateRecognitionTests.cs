using System.Globalization;
using Huskety.App.Application.Tasks;
using Huskety.App.Infrastructure.Recognition;
using Huskety.App.Tests.Persistence;

namespace Huskety.App.Tests.Recognition;

/// <summary>Erkennung in den weiteren Sprachen der App. Die Uhr steht auf Sonntag, 1. Maerz 2026, 08:30.</summary>
public sealed class LocalDateRecognitionTests : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;
    private readonly DateRecognizer _recognizer = new(new TestClock());

    public void Dispose() => CultureInfo.CurrentUICulture = _previous;

    [Theory]
    [InlineData("es", "Comprar pan hoy", "Comprar pan", "2026-03-01")]
    [InlineData("es", "Comprar pan mañana", "Comprar pan", "2026-03-02")]
    [InlineData("es", "Comprar pan pasado mañana", "Comprar pan", "2026-03-03")]
    [InlineData("es", "Dentista el miércoles", "Dentista", "2026-03-04")]
    [InlineData("es", "Dentista el próximo lunes", "Dentista", "2026-03-02")]
    [InlineData("es", "Dentista el lunes que viene", "Dentista", "2026-03-02")]
    [InlineData("es", "Informe en 2 semanas", "Informe", "2026-03-15")]
    [InlineData("es", "Regalo el 24/12", "Regalo", "2026-12-24")]
    [InlineData("fr", "Acheter du pain aujourd'hui", "Acheter du pain", "2026-03-01")]
    [InlineData("fr", "Acheter du pain aujourd’hui", "Acheter du pain", "2026-03-01")]
    [InlineData("fr", "Acheter du pain demain", "Acheter du pain", "2026-03-02")]
    [InlineData("fr", "Acheter du pain après-demain", "Acheter du pain", "2026-03-03")]
    [InlineData("fr", "Dentiste vendredi prochain", "Dentiste", "2026-03-06")]
    [InlineData("fr", "Dentiste le prochain lundi", "Dentiste", "2026-03-02")]
    [InlineData("da", "Møde på næste fredag", "Møde", "2026-03-06")]
    [InlineData("nb", "Møte på neste fredag", "Møte", "2026-03-06")]
    [InlineData("fr", "Rapport dans 3 jours", "Rapport", "2026-03-04")]
    [InlineData("fr", "Impôts le 15/02/2030", "Impôts", "2030-02-15")]
    [InlineData("it", "Comprare il pane oggi", "Comprare il pane", "2026-03-01")]
    [InlineData("it", "Comprare il pane domani", "Comprare il pane", "2026-03-02")]
    [InlineData("it", "Comprare il pane dopodomani", "Comprare il pane", "2026-03-03")]
    [InlineData("it", "Dentista lunedì prossimo", "Dentista", "2026-03-02")]
    [InlineData("it", "Relazione tra 1 settimana", "Relazione", "2026-03-08")]
    [InlineData("it", "Regalo il 24/12", "Regalo", "2026-12-24")]
    [InlineData("da", "Ring til mor i dag", "Ring til mor", "2026-03-01")]
    [InlineData("da", "Ring til mor i morgen", "Ring til mor", "2026-03-02")]
    [InlineData("da", "Ring til mor i overmorgen", "Ring til mor", "2026-03-03")]
    [InlineData("da", "Møde på mandag", "Møde", "2026-03-02")]
    [InlineData("da", "Rapport om 3 dage", "Rapport", "2026-03-04")]
    [InlineData("da", "Gave d. 24.12.", "Gave", "2026-12-24")]
    [InlineData("nb", "Ringe mor i morgen", "Ringe mor", "2026-03-02")]
    [InlineData("nb", "Møte på lørdag", "Møte", "2026-03-07")]
    [InlineData("nb", "Rapport om 2 uker", "Rapport", "2026-03-15")]
    [InlineData("nb", "Gave den 24.12.", "Gave", "2026-12-24")]
    public void Recognize_TagInDerSpracheDerApp_ErkenntTag(string language, string text, string title, string date)
    {
        var result = Recognize(language, text);

        Assert.NotNull(result);
        Assert.Equal((title, Day(date)), (result.Title, result.Date));
        Assert.Null(result.Time);
    }

    [Theory]
    [InlineData("es", "Dentista mañana a las 9", "Dentista", 9, 0)]
    [InlineData("es", "Dentista mañana a las 5 de la tarde", "Dentista", 17, 0)]
    [InlineData("es", "Dentista mañana a las 9 de la mañana", "Dentista", 9, 0)]
    [InlineData("es", "Dentista mañana a las 9:30 pm", "Dentista", 21, 30)]
    [InlineData("es", "Dentista mañana a las 12 am", "Dentista", 0, 0)]
    [InlineData("es", "Dentista mañana a las 12 de la noche", "Dentista", 0, 0)]
    [InlineData("es", "Dentista mañana a las 10 de la noche", "Dentista", 22, 0)]
    [InlineData("es", "Dentista mañana a las 12 de la tarde", "Dentista", 12, 0)]
    [InlineData("es", "Dentista mañana 5 de la tarde", "Dentista", 17, 0)]
    [InlineData("es", "Dentista mañana 12 de la noche", "Dentista", 0, 0)]
    [InlineData("fr", "Dentiste demain 8 du soir", "Dentiste", 20, 0)]
    [InlineData("it", "Dentista domani 9 di sera", "Dentista", 21, 0)]
    [InlineData("nb", "Tannlege i morgen 8 om kvelden", "Tannlege", 20, 0)]
    [InlineData("fr", "Dentiste demain à 9h", "Dentiste", 9, 0)]
    [InlineData("fr", "Dentiste demain 9h30", "Dentiste", 9, 30)]
    [InlineData("fr", "Dentiste lundi à 8 heures du soir", "Dentiste", 20, 0)]
    [InlineData("it", "Dentista domani alle 9", "Dentista", 9, 0)]
    [InlineData("it", "Dentista domani alle 9:30 di sera", "Dentista", 21, 30)]
    [InlineData("da", "Tandlæge i morgen kl. 9", "Tandlæge", 9, 0)]
    [InlineData("da", "Tandlæge i morgen kl. 9.30", "Tandlæge", 9, 30)]
    [InlineData("nb", "Tannlege i morgen klokka 8 om kvelden", "Tannlege", 20, 0)]
    [InlineData("nb", "Tannlege kl. 14:15 i morgen", "Tannlege", 14, 15)]
    public void Recognize_UhrzeitInDerSpracheDerApp_ErkenntUhrzeit(string language, string text, string title, int hour, int minute)
    {
        var result = Recognize(language, text);

        Assert.NotNull(result);
        Assert.Equal((title, Day("2026-03-02")), (result.Title, result.Date));
        Assert.Equal(new TimeOnly(hour, minute), result.Time);
    }

    /// <summary>"næste" und "neste" legen den Tag wie "naechsten" in die Folgewoche. Die Uhr steht hier auf Dienstag, 3. Maerz.</summary>
    [Theory]
    [InlineData("da", "Sport næste fredag")]
    [InlineData("nb", "Sport neste fredag")]
    public void Recognize_NaechsterWochentagNordisch_LiegtInDerFolgewoche(string language, string text)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        var clock = new TestClock();
        clock.Advance(TimeSpan.FromDays(2));

        var result = new DateRecognizer(clock).Recognize(text);

        Assert.NotNull(result);
        Assert.Equal(("Sport", Day("2026-03-13")), (result.Title, result.Date));
    }

    [Theory]
    [InlineData("da", "Løb hver morgen")]
    [InlineData("da", "God morgen-kaffe")]
    [InlineData("nb", "Løpe hver morgen")]
    [InlineData("es", "Correr por la mañana")]
    [InlineData("es", "Añadir 1/2 litro de leche")]
    [InlineData("fr", "Table à 9 personnes")]
    [InlineData("it", "Aprire 24/7")]
    [InlineData("de", "Saft 24/12 mischen")]
    [InlineData("en", "Learn the word mañana")]
    public void Recognize_KeinTagGemeint_GibtNullZurueck(string language, string text) =>
        Assert.Null(Recognize(language, text));

    [Theory]
    [InlineData("fr")]
    [InlineData("nb")]
    public void Recognize_DeutschUndEnglisch_GeltenInJederSprache(string language)
    {
        Assert.Equal(Day("2026-03-02"), Recognize(language, "Zahnarzt am Montag")?.Date);
        Assert.Equal(Day("2026-03-02"), Recognize(language, "Dentist tomorrow")?.Date);
    }

    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private DateRecognition? Recognize(string language, string text)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        return _recognizer.Recognize(text);
    }
}
