using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Primitives;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Liest die Sprache aus <c>Accept-Language</c> wie ASP.NET Core, fuehrt aber jedes Norwegisch ("no", "nn", "nn-NO") auf die
/// vorhandenen Texte in Bokmål ("nb") zurueck. .NET kennt diesen Rueckfall nicht.
/// </summary>
internal sealed class NorwegianAcceptLanguageProvider : AcceptLanguageHeaderRequestCultureProvider
{
    private const string _bokmal = "nb";

    public override async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var result = await base.DetermineProviderCultureResult(httpContext);
        return result is null ? null : new ProviderCultureResult([.. result.Cultures.Select(WithTexts)], [.. result.UICultures.Select(WithTexts)]);
    }

    private static StringSegment WithTexts(StringSegment culture)
    {
        var language = culture.Value?.Split('-')[0];
        return string.Equals(language, "no", StringComparison.OrdinalIgnoreCase) || string.Equals(language, "nn", StringComparison.OrdinalIgnoreCase)
            ? _bokmal
            : culture;
    }
}
