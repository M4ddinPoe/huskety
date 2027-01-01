using Huskety.Server.Api.Composition;
using Microsoft.AspNetCore.Http;

namespace Huskety.Server.Tests.Languages;

public sealed class NorwegianAcceptLanguageProviderTests
{
    [Theory]
    [InlineData("no", "nb")]
    [InlineData("nn-NO", "nb")]
    [InlineData("NN", "nb")]
    [InlineData("nb-NO", "nb-NO")]
    [InlineData("da", "da")]
    [InlineData("nn;q=0.5, fr;q=0.9", "fr,nb")]
    public async Task Determine_AcceptLanguage_FuehrtNorwegischAufBokmalZurueck(string header, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptLanguage = header;

        var result = await new NorwegianAcceptLanguageProvider().DetermineProviderCultureResult(context);

        Assert.NotNull(result);
        Assert.Equal(expected, string.Join(',', result.UICultures));
        Assert.Equal(expected, string.Join(',', result.Cultures));
    }

    [Fact]
    public async Task Determine_OhneHeader_LiefertNichts() =>
        Assert.Null(await new NorwegianAcceptLanguageProvider().DetermineProviderCultureResult(new DefaultHttpContext()));
}
