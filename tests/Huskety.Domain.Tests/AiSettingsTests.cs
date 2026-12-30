using Huskety.Domain.Ai;

namespace Huskety.Domain.Tests;

public sealed class AiSettingsTests
{
    [Theory]
    [InlineData("https://api.mistral.ai/v1", true)]
    [InlineData("http://ki.intern:8080/v1", true)]
    [InlineData("ftp://api.mistral.ai", false)]
    [InlineData("api.mistral.ai/v1", false)]
    [InlineData("https://nutzer:pw@api.mistral.ai/v1", false)]
    [InlineData("https://api.mistral.ai/v1?key=x", false)]
    [InlineData("https://api.mistral.ai/v1#x", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidBaseUrl_Eingabe_NurHttpOhneAnmeldedatenAbfrageUndFragment(string? baseUrl, bool expected) =>
        Assert.Equal(expected, AiSettings.IsValidBaseUrl(baseUrl));

    [Theory]
    [InlineData("mistral-small-latest", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("mit leerzeichen", false)]
    public void IsValidModel_Eingabe_PflichtOhneLeerzeichen(string? model, bool expected) =>
        Assert.Equal(expected, AiSettings.IsValidModel(model));

    [Fact]
    public void IsValidModel_LaengeGrenzwerte_HoechstensZweihundert()
    {
        Assert.True(AiSettings.IsValidModel(new string('m', AiSettings.MaxModelLength)));
        Assert.False(AiSettings.IsValidModel(new string('m', AiSettings.MaxModelLength + 1)));
    }

    [Theory]
    [InlineData("sk-beispiel", true)]
    [InlineData("mit leerzeichen", false)]
    [InlineData("zeile\numbruch", false)]
    [InlineData("", false)]
    public void IsValidKey_Eingabe_OhneLeerUndSteuerzeichen(string key, bool expected) =>
        Assert.Equal(expected, AiSettings.IsValidKey(key));

    [Fact]
    public void IsValidKey_LaengeGrenzwerte_HoechstensTausend()
    {
        Assert.True(AiSettings.IsValidKey(new string('k', AiSettings.MaxKeyLength)));
        Assert.False(AiSettings.IsValidKey(new string('k', AiSettings.MaxKeyLength + 1)));
    }

    [Fact]
    public void Create_OhneEigeneAngaben_EigeneZugaengeVoreingestelltUndOhneSchluessel()
    {
        var now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

        var settings = AiSettings.Create(AiSettings.DefaultBaseUrl, "mistral-small-latest", allowOwnProviders: true, now);

        Assert.Equal((AiSettings.SingletonId, "https://api.mistral.ai/v1", true, null, now),
            (settings.Id, settings.BaseUrl, settings.AllowOwnProviders, settings.ProtectedKey, settings.UpdatedAt));
    }
}
