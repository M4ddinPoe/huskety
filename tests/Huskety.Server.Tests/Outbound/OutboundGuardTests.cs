using System.Net;
using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Outbound;
using Huskety.Server.Infrastructure.Outbound;

namespace Huskety.Server.Tests.Outbound;

public sealed class OutboundGuardTests
{
    private static OutboundGuard CreateGuard(string allow = "", FakeHostResolver? resolver = null) =>
        new(
            new HusketySettings(
                "Host=unused", null, "UTC", [], NetworkListParser.Parse(allow, HusketySettingsReader.OutboundAllowKey)),
            resolver ?? new FakeHostResolver());

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("127.0.0.1")]
    [InlineData("127.10.20.30")]
    [InlineData("10.0.0.1")]
    [InlineData("100.64.0.1")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("fd00::1")]
    [InlineData("fc00::1")]
    [InlineData("fe80::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("::ffff:169.254.169.254")]
    [InlineData("64:ff9b::a00:1")]
    public void IsBlocked_InterneAdresse_IstGesperrt(string address)
    {
        Assert.True(CreateGuard().IsBlocked(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("93.184.215.14")]
    [InlineData("172.32.0.1")]
    [InlineData("100.128.0.1")]
    [InlineData("2606:4700::1111")]
    [InlineData("::ffff:93.184.215.14")]
    [InlineData("64:ff9b::5db8:d70e")]
    public void IsBlocked_OeffentlicheAdresse_IstErlaubt(string address)
    {
        Assert.False(CreateGuard().IsBlocked(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("10.0.0.5", "10.0.0.5", false)]
    [InlineData("10.0.0.5", "10.0.0.6", true)]
    [InlineData("192.168.0.0/24", "192.168.0.200", false)]
    [InlineData("192.168.0.0/24", "192.168.1.1", true)]
    [InlineData("10.0.0.5", "::ffff:10.0.0.5", false)]
    [InlineData("fd00::/64", "fd00::1", false)]
    [InlineData("fd00::/64", "fd00:0:0:1::1", true)]
    [InlineData("10.0.0.5, fd00::1", "fd00::1", false)]
    public void IsBlocked_MitFreigabe_GibtNurFreigegebeneZieleFrei(string allow, string address, bool blocked)
    {
        Assert.Equal(blocked, CreateGuard(allow).IsBlocked(IPAddress.Parse(address)));
    }

    [Fact]
    public async Task ResolveAsync_NameOhneAdresse_LehntAb()
    {
        var guard = CreateGuard();

        await Assert.ThrowsAsync<OutboundBlockedException>(
            () => guard.ResolveAsync("unbekannt.example", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResolveAsync_OeffentlicherName_LiefertDieGepruefteAdresse()
    {
        var guard = CreateGuard(resolver: new FakeHostResolver(("ntfy.example", ["::ffff:93.184.215.14"])));

        var addresses = await guard.ResolveAsync("ntfy.example", TestContext.Current.CancellationToken);

        Assert.Equal([IPAddress.Parse("93.184.215.14")], addresses);
    }
}
