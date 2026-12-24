using System.Globalization;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class DueTextsTests
{
    private static readonly DateOnly _today = new(2026, 3, 1);
    private static readonly TimeOnly _five = new(17, 0);

    private static string Clock => _five.ToString("t", CultureInfo.CurrentCulture);

    [Fact]
    public void Summary_NaheTage_NenntDenTagBeimNamen()
    {
        Assert.Equal($"{Strings.DayYesterday}, {Clock}", DueTexts.Summary(_today.AddDays(-1), _five, _today));
        Assert.Equal(Strings.DayToday, DueTexts.Summary(_today, null, _today));
        Assert.Equal(Strings.DayTomorrow, DueTexts.Summary(_today.AddDays(1), null, _today));
    }

    [Fact]
    public void Summary_FernerTag_NenntDasDatum()
    {
        var day = _today.AddDays(10);

        Assert.Equal(day.ToString("d", CultureInfo.CurrentCulture), DueTexts.Summary(day, null, _today));
    }

    [Fact]
    public void Overdue_HeuteMitUhrzeit_NenntDieUhrzeit() =>
        Assert.Equal(Strings.Format(nameof(Strings.OverdueShort), Clock), DueTexts.Overdue(_today, _five, _today));

    [Fact]
    public void OverdueLong_Gestern_NenntTagUndUhrzeit() =>
        Assert.Equal(
            Strings.Format(nameof(Strings.OverdueLong), $"{Strings.YesterdayInline}, {Clock}"),
            DueTexts.OverdueLong(_today.AddDays(-1), _five, _today));
}
