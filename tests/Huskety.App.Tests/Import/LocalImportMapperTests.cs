using Huskety.App.Application.Lists;
using Huskety.App.Infrastructure.Import;
using Huskety.App.Infrastructure.Sync;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

public sealed class LocalImportMapperTests
{
    [Fact]
    public void ToTask_UhrzeitOhneTag_BehaeltDieUhrzeit()
    {
        var source = new ExportTask(
            Guid.NewGuid(), Guid.NewGuid(), "Titel", null, null, "09:00", null, false, null, 1, DateTime.UnixEpoch, DateTime.UnixEpoch);

        var task = LocalImportMapper.ToTask(source, DateTimeOffset.UnixEpoch);

        Assert.Null(task.DueDate.Value);
        Assert.Equal(new TimeOnly(9, 0), task.DueTime.Value);
    }

    [Theory]
    [InlineData("clock-3")]
    [InlineData("shopping-cart")]
    [InlineData("grid-3x3")]
    [InlineData("clock-12")]
    public void IconName_NachIconFromName_ergibtDenLucideSchluessel(string lucide)
    {
        var stored = SyncAppearance.IconFromName(lucide);

        Assert.Equal(lucide, SyncAppearance.IconName(stored));
    }

    [Theory]
    [InlineData("Clock3")]
    [InlineData("Foo")]
    [InlineData("clock3")]
    [InlineData("~foo")]
    [InlineData("~Foo")]
    public void IconName_GespeicherterUnbekannterWert_GehtUnveraendertHinaus(string stored)
    {
        Assert.Equal(stored, SyncAppearance.IconName(stored));
    }

    [Theory]
    [InlineData("ShoppingCart")]
    [InlineData("House")]
    [InlineData("~foo")]
    [InlineData("~ShoppingCart")]
    public void IconName_NachIconFromName_BehaeltWieAppSymbolAussehendeSchluesselUnveraendert(string key)
    {
        var stored = SyncAppearance.IconFromName(key);

        Assert.Equal(key, SyncAppearance.IconName(stored));
        Assert.False(ListPalette.IsValidIcon(stored));
    }

    [Theory]
    [InlineData("Foo")]
    [InlineData("Clock3")]
    public void IconFromName_UnbekannterWertMitGrossbuchstaben_BleibtUnveraendert(string key)
    {
        Assert.Equal(key, SyncAppearance.IconFromName(key));
    }

    [Theory]
    [InlineData("clock3")]
    [InlineData("shopping--cart")]
    [InlineData("my_icon")]
    public void IconName_NachIconFromName_BehaeltUnbekannteSchluesselUnveraendert(string key)
    {
        var stored = SyncAppearance.IconFromName(key);

        Assert.Equal(key, SyncAppearance.IconName(stored));
    }
}
