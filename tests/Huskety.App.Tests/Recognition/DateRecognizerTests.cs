using Huskety.App.Infrastructure.Recognition;
using Huskety.App.Tests.Persistence;

namespace Huskety.App.Tests.Recognition;

/// <summary>Die Uhr steht auf Sonntag, 1. Maerz 2026, 08:30.</summary>
public sealed class DateRecognizerTests
{
    private readonly DateRecognizer _recognizer = new(new TestClock());

    [Fact]
    public void Recognize_MorgenNeunUhrZahnarzt_TrenntTitelTagUndUhrzeit()
    {
        var result = _recognizer.Recognize("Morgen 9 Uhr Zahnarzt");

        Assert.NotNull(result);
        Assert.Equal("Zahnarzt", result.Title);
        Assert.Equal(new DateOnly(2026, 3, 2), result.Date);
        Assert.Equal(new TimeOnly(9, 0), result.Time);
    }

    [Theory]
    [InlineData("Milch heute", "Milch", 2026, 3, 1)]
    [InlineData("Milch today", "Milch", 2026, 3, 1)]
    [InlineData("Milch übermorgen", "Milch", 2026, 3, 3)]
    [InlineData("Milch day after tomorrow", "Milch", 2026, 3, 3)]
    [InlineData("Zahnarzt am Montag", "Zahnarzt", 2026, 3, 2)]
    [InlineData("Dentist on friday", "Dentist", 2026, 3, 6)]
    [InlineData("Sport Sonntag", "Sport", 2026, 3, 8)]
    [InlineData("Milch in 3 Tagen", "Milch", 2026, 3, 4)]
    [InlineData("Report in 2 weeks", "Report", 2026, 3, 15)]
    [InlineData("Geschenk 24.12.", "Geschenk", 2026, 12, 24)]
    [InlineData("Steuer am 15.2.", "Steuer", 2027, 2, 15)]
    [InlineData("Steuer 15.2.2030", "Steuer", 2030, 2, 15)]
    [InlineData("Pay rent 2026-04-01", "Pay rent", 2026, 4, 1)]
    public void Recognize_TagOhneUhrzeit_ErkenntTagUndKeineUhrzeit(string text, string title, int year, int month, int day)
    {
        var result = _recognizer.Recognize(text);

        Assert.NotNull(result);
        Assert.Equal(title, result.Title);
        Assert.Equal(new DateOnly(year, month, day), result.Date);
        Assert.Null(result.Time);
    }

    [Theory]
    [InlineData("Meeting tomorrow at 9:30 pm", 21, 30)]
    [InlineData("Meeting tomorrow 9am", 9, 0)]
    [InlineData("Meeting tomorrow 12 am", 0, 0)]
    [InlineData("morgen um 14:15 Meeting", 14, 15)]
    [InlineData("morgen 9.30 Uhr Meeting", 9, 30)]
    [InlineData("Meeting morgen 18h", 18, 0)]
    public void Recognize_MitUhrzeit_ErkenntUhrzeit(string text, int hour, int minute)
    {
        var result = _recognizer.Recognize(text);

        Assert.NotNull(result);
        Assert.Equal("Meeting", result.Title);
        Assert.Equal(new TimeOnly(hour, minute), result.Time);
    }

    [Fact]
    public void Recognize_AmInUhrzeitVorWochentag_GehoertZurUhrzeit()
    {
        var result = _recognizer.Recognize("9 am Montag Termin");

        Assert.NotNull(result);
        Assert.Equal("Termin", result.Title);
        Assert.Equal(new DateOnly(2026, 3, 2), result.Date);
        Assert.Equal(new TimeOnly(9, 0), result.Time);
    }

    [Theory]
    [InlineData("Zahnarzt am 9:30 Montag", "Zahnarzt")]
    [InlineData("Dentist on 9:30 Monday", "Dentist")]
    [InlineData("Geschenk am 9:30 24.12.", "Geschenk")]
    [InlineData("Zahnarzt am 9:30, Montag", "Zahnarzt")]
    [InlineData("Zahnarzt am 9:30, Montag Termin", "Zahnarzt Termin")]
    [InlineData("Dentist on 9:30; Monday", "Dentist")]
    public void Recognize_UhrzeitZwischenPraefixUndTag_EntferntPraefixAusTitel(string text, string title)
    {
        var result = _recognizer.Recognize(text);

        Assert.NotNull(result);
        Assert.Equal(new TimeOnly(9, 30), result.Time);
        Assert.Equal(title, result.Title);
    }

    [Theory]
    [InlineData("Zahnarzt morgen am 9:30", "Zahnarzt")]
    [InlineData("Dentist tomorrow on 9:30", "Dentist")]
    [InlineData("Zahnarzt am Montag am 9:30", "Zahnarzt")]
    public void Recognize_PraefixVorUhrzeitNachTag_EntferntPraefixAusTitel(string text, string title)
    {
        var result = _recognizer.Recognize(text);

        Assert.NotNull(result);
        Assert.Equal(new TimeOnly(9, 30), result.Time);
        Assert.Equal(title, result.Title);
    }

    /// <summary>Die Uhr steht hier auf Dienstag, 3. Maerz 2026.</summary>
    [Theory]
    [InlineData("Sport next friday", 2026, 3, 13)]
    [InlineData("Sport nächsten Freitag", 2026, 3, 13)]
    [InlineData("Sport friday", 2026, 3, 6)]
    [InlineData("Sport next sunday", 2026, 3, 15)]
    public void Recognize_NaechsterWochentag_LiegtInDerFolgewoche(string text, int year, int month, int day)
    {
        var clock = new TestClock();
        clock.Advance(TimeSpan.FromDays(2));
        var result = new DateRecognizer(clock).Recognize(text);

        Assert.NotNull(result);
        Assert.Equal("Sport", result.Title);
        Assert.Equal(new DateOnly(year, month, day), result.Date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Milch kaufen")]
    [InlineData("Um 9 Uhr Zahnarzt")]
    [InlineData("morgen")]
    [InlineData("31.2. Termin")]
    [InlineData("Preis 3.50 Euro")]
    [InlineData("Zahnarzt in 9:30 3 Tagen")]
    public void Recognize_KeinDatumOderKeinTitel_GibtNullZurueck(string text)
    {
        Assert.Null(_recognizer.Recognize(text));
    }

    [Fact]
    public void Recognize_UngueltigeUhrzeit_WirdNichtAlsUhrzeitErkannt()
    {
        var result = _recognizer.Recognize("morgen 25 Uhr Termin");

        Assert.NotNull(result);
        Assert.Null(result.Time);
    }
}
