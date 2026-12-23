using Huskety.App.Application.Lists;

namespace Huskety.App.Tests.Lists;

public sealed class ListPaletteTests
{
    [Theory]
    [InlineData("#AABBCC")]
    [InlineData("#aabbcc")]
    public void IsValidColor_GueltigeHexFarbe_IstWahr(string color) =>
        Assert.True(ListPalette.IsValidColor(color));

    [Theory]
    [InlineData("#AABBCC\n")]
    [InlineData("#AABBCC ")]
    [InlineData("AABBCC")]
    [InlineData("#AABBC")]
    [InlineData(null)]
    public void IsValidColor_UngueltigeFarbe_IstFalsch(string? color) =>
        Assert.False(ListPalette.IsValidColor(color));

    [Theory]
    [InlineData("#FFFFFF", true)]
    [InlineData("#E07B39", false)]
    [InlineData("#e07b39", false)]
    [InlineData("#FFCC00", true)]
    [InlineData("#000000", false)]
    [InlineData("#3B7DD8", false)]
    [InlineData("nope", false)]
    public void PrefersDarkIcon_Hintergrund_WaehltKontrastreicheIconFarbe(string color, bool expected) =>
        Assert.Equal(expected, ListPalette.PrefersDarkIcon(color));
}
