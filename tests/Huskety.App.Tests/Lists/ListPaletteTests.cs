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
}
