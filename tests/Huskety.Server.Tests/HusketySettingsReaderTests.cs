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
        Assert.Null(settings.PublicUrl);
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
    public void Parse_IpUndNetz_LiefertBeideAlsNetz()
    {
        var proxies = TrustedProxyParser.Parse("10.0.0.5, 172.30.0.0/24");

        Assert.Equal(2, proxies.Count);
        Assert.True(proxies[0].Contains(IPAddress.Parse("10.0.0.5")));
        Assert.False(proxies[0].Contains(IPAddress.Parse("10.0.0.6")));
        Assert.True(proxies[1].Contains(IPAddress.Parse("172.30.0.17")));
    }

    [Fact]
    public void Parse_UngueltigerEintrag_BeendetMitMeldung()
    {
        Assert.Throws<StartupException>(() => TrustedProxyParser.Parse("kein-proxy"));
    }
}
