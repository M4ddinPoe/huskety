using Huskety.App.Infrastructure.Recognition;

namespace Huskety.App.Tests.Recognition;

public sealed class DateRulesTests
{
    private readonly DateRules _rules = new(RecognitionLanguages.GermanAndEnglish);

    [Theory]
    [InlineData(2026, 3, 1, 2028, 2, 29)]
    [InlineData(2027, 12, 1, 2028, 2, 29)]
    [InlineData(2028, 2, 29, 2028, 2, 29)]
    [InlineData(2028, 3, 1, 2032, 2, 29)]
    [InlineData(2024, 3, 1, 2028, 2, 29)]
    public void Find_SchalttagOhneJahr_LiegtImNaechstenSchaltjahr(
        int todayYear, int todayMonth, int todayDay, int year, int month, int day)
    {
        var today = new DateOnly(todayYear, todayMonth, todayDay);

        var hit = _rules.Find("29.2.", today);

        Assert.NotNull(hit);
        Assert.Equal(new DateOnly(year, month, day), hit.Value);
    }

    [Fact]
    public void Find_TagOhneJahrHeute_GiltHeute()
    {
        var hit = _rules.Find("1.3.", new DateOnly(2026, 3, 1));

        Assert.NotNull(hit);
        Assert.Equal(new DateOnly(2026, 3, 1), hit.Value);
    }

    [Fact]
    public void Find_TagOhneJahrBereitsVorbei_GiltImNaechstenJahr()
    {
        var hit = _rules.Find("28.2.", new DateOnly(2026, 3, 1));

        Assert.NotNull(hit);
        Assert.Equal(new DateOnly(2027, 2, 28), hit.Value);
    }

    [Fact]
    public void Find_SchalttagMitJahrOhneSchaltjahr_GibtNullZurueck()
    {
        Assert.Null(_rules.Find("29.2.2027", new DateOnly(2026, 3, 1)));
    }

    // 2026-03-02 ist ein Montag, 2026-03-08 ein Sonntag.
    [Theory]
    [InlineData("next monday", 2026, 3, 2, 2026, 3, 9)]
    [InlineData("next sunday", 2026, 3, 2, 2026, 3, 15)]
    [InlineData("next monday", 2026, 3, 8, 2026, 3, 9)]
    [InlineData("next sunday", 2026, 3, 8, 2026, 3, 15)]
    [InlineData("next friday", 2026, 3, 8, 2026, 3, 13)]
    [InlineData("next friday", 2026, 3, 2, 2026, 3, 13)]
    [InlineData("naechsten Montag", 2026, 3, 8, 2026, 3, 9)]
    public void Find_NextWochentag_LiegtInDerKalenderwocheNachHeute(
        string text, int todayYear, int todayMonth, int todayDay, int year, int month, int day)
    {
        var hit = _rules.Find(text, new DateOnly(todayYear, todayMonth, todayDay));

        Assert.NotNull(hit);
        Assert.Equal(new DateOnly(year, month, day), hit.Value);
    }
}
