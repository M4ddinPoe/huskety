using Huskety.Domain.Accounts;

namespace Huskety.Domain.Tests;

public sealed class NtfySettingsTests
{
    [Theory]
    [InlineData("a", true)]
    [InlineData("Anna_Erinnerungen-2", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("mit leerzeichen", false)]
    [InlineData("pfad/thema", false)]
    [InlineData("ümlaut", false)]
    public void IsValidTopic_Eingabe_PrueftZeichenUndLaenge(string? topic, bool expected) =>
        Assert.Equal(expected, NtfySettings.IsValidTopic(topic));

    [Fact]
    public void IsValidTopic_LaengeGrenzwerte_HoechstensVierundsechzig()
    {
        Assert.True(NtfySettings.IsValidTopic(new string('a', NtfySettings.MaxTopicLength)));
        Assert.False(NtfySettings.IsValidTopic(new string('a', NtfySettings.MaxTopicLength + 1)));
    }

    [Theory]
    [InlineData("https://ntfy.sh", true)]
    [InlineData("http://ntfy.intern:8080/pfad", true)]
    [InlineData("ftp://ntfy.sh", false)]
    [InlineData("ntfy.sh", false)]
    [InlineData("https://nutzer:pw@ntfy.sh", false)]
    [InlineData("https://ntfy.sh/?auth=x", false)]
    [InlineData("https://ntfy.sh/#x", false)]
    [InlineData("", false)]
    public void IsValidServerUrl_Eingabe_NurHttpOhneAnmeldedatenAbfrageUndFragment(string serverUrl, bool expected) =>
        Assert.Equal(expected, NtfySettings.IsValidServerUrl(serverUrl));

    [Fact]
    public void Change_NachFehler_SetztLetztenFehlerZurueck()
    {
        var now = new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);
        var settings = NtfySettings.Create(Guid.NewGuid(), null, "alt", hideTitle: false, now);

        settings.Change("https://ntfy.sh", "neu", hideTitle: true, now.AddMinutes(1));

        Assert.Equal(("https://ntfy.sh", "neu", true, null, now.AddMinutes(1)),
            (settings.ServerUrl, settings.Topic, settings.HideTitle, settings.LastError, settings.UpdatedAt));
    }
}
