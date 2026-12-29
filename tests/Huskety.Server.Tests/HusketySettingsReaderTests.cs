using System.Net;
using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Startup;
using Microsoft.Extensions.Configuration;

namespace Huskety.Server.Tests;

public sealed class HusketySettingsReaderTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value))
            .Build();

    [Fact]
    public void Read_OhneDatenbank_BeendetMitKlarerMeldung()
    {
        var exception = Assert.Throws<StartupException>(() => HusketySettingsReader.Read(Config()));

        Assert.Contains("HUSKETY_DB", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_NurDatenbank_NutztUtcUndKeineProxys()
    {
        var settings = HusketySettingsReader.Read(Config(("HUSKETY_DB", "Host=db")));

        Assert.Equal("UTC", settings.DefaultTimeZone);
        Assert.Empty(settings.TrustedProxies);
        Assert.Empty(settings.OutboundAllow);
        Assert.Null(settings.PublicUrl);
    }

    [Fact]
    public void Read_AusgehendeFreigaben_WerdenAlsNetzeUebernommen()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_OUTBOUND_ALLOW", "10.0.0.5, fd00::/64"));

        var allow = HusketySettingsReader.Read(config).OutboundAllow;

        Assert.Equal(2, allow.Count);
        Assert.True(allow[0].Contains(IPAddress.Parse("10.0.0.5")));
        Assert.False(allow[0].Contains(IPAddress.Parse("10.0.0.6")));
        Assert.True(allow[1].Contains(IPAddress.Parse("fd00::1")));
    }

    [Fact]
    public void Read_UngueltigeAusgehendeFreigabe_BeendetMitMeldungZurVariable()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_OUTBOUND_ALLOW", "intern.example"));

        var exception = Assert.Throws<StartupException>(() => HusketySettingsReader.Read(config));

        Assert.Contains("HUSKETY_OUTBOUND_ALLOW", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_UngueltigeZeitzone_BeendetMitMeldung()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_DEFAULT_TIMEZONE", "Mars/Olympus"));

        Assert.Throws<StartupException>(() => HusketySettingsReader.Read(config));
    }

    [Fact]
    public void Read_GueltigeZeitzone_WirdUebernommen()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_DEFAULT_TIMEZONE", "Europe/Berlin"));

        Assert.Equal("Europe/Berlin", HusketySettingsReader.Read(config).DefaultTimeZone);
    }

    [Fact]
    public void Read_UngueltigeOeffentlicheAdresse_BeendetMitMeldung()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_PUBLIC_URL", "kein-link"));

        Assert.Throws<StartupException>(() => HusketySettingsReader.Read(config));
    }

    [Fact]
    public void Read_NtfyStandardadresse_WirdUebernommen()
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_NTFY_DEFAULT_URL", " https://ntfy.sh "));

        Assert.Equal(new Uri("https://ntfy.sh"), HusketySettingsReader.Read(config).NtfyDefaultUrl);
    }

    [Theory]
    [InlineData("kein-link")]
    [InlineData("ftp://ntfy.sh")]
    [InlineData("https://nutzer:pw@ntfy.sh")]
    [InlineData("https://ntfy.sh/?x=1")]
    public void Read_UngueltigeNtfyStandardadresse_BeendetMitMeldungZurVariable(string value)
    {
        var config = Config(("HUSKETY_DB", "Host=db"), ("HUSKETY_NTFY_DEFAULT_URL", value));

        var exception = Assert.Throws<StartupException>(() => HusketySettingsReader.Read(config));

        Assert.Contains("HUSKETY_NTFY_DEFAULT_URL", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_IpUndNetz_LiefertBeideAlsNetz()
    {
        var proxies = NetworkListParser.Parse("10.0.0.5, 172.30.0.0/24", HusketySettingsReader.TrustedProxiesKey);

        Assert.Equal(2, proxies.Count);
        Assert.True(proxies[0].Contains(IPAddress.Parse("10.0.0.5")));
        Assert.False(proxies[0].Contains(IPAddress.Parse("10.0.0.6")));
        Assert.True(proxies[1].Contains(IPAddress.Parse("172.30.0.17")));
    }

    [Fact]
    public void Parse_UngueltigerEintrag_BeendetMitMeldung()
    {
        Assert.Throws<StartupException>(
            () => NetworkListParser.Parse("kein-proxy", HusketySettingsReader.TrustedProxiesKey));
    }
}
