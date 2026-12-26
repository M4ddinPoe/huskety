using System.Net;
using Huskety.App.Application.Account;

namespace Huskety.App.Tests.Account;

public sealed class AddressAndVersionRulesTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.178.20")]
    [InlineData("169.254.1.1")]
    [InlineData("100.64.0.1")]
    [InlineData("100.127.255.255")]
    [InlineData("::1")]
    [InlineData("fd12:3456::1")]
    [InlineData("fe80::1")]
    [InlineData("::ffff:192.168.1.5")]
    public void IsPrivate_PrivateAdresse_IstErlaubt(string address)
    {
        Assert.True(PrivateNetworks.IsPrivate(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("100.128.0.1")]
    [InlineData("192.169.0.1")]
    [InlineData("2001:db8::1")]
    public void IsPrivate_OeffentlicheAdresse_IstNichtErlaubt(string address)
    {
        Assert.False(PrivateNetworks.IsPrivate(IPAddress.Parse(address)));
    }

    [Fact]
    public async Task CheckAsync_OhneSchema_NimmtHttpsAn()
    {
        var check = await ServerAddressRules.CheckAsync("huskety.example.org", new FakeHostResolver(), _ct);

        Assert.Equal(AddressStatus.Secure, check.Status);
        Assert.Equal("https://huskety.example.org/", check.Address?.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("ftp://example.org")]
    [InlineData("https://user:pw@example.org")]
    public async Task CheckAsync_UngueltigeAdresse_WirdAbgewiesen(string input)
    {
        var check = await ServerAddressRules.CheckAsync(input, new FakeHostResolver(), _ct);

        Assert.Equal(AddressStatus.Invalid, check.Status);
    }

    [Fact]
    public async Task CheckAsync_HttpMitGemischtenAdressen_WirdAbgewiesen()
    {
        var check = await ServerAddressRules.CheckAsync("http://rebind.example", new FakeHostResolver("192.168.0.2", "8.8.8.8"), _ct);

        Assert.Equal(AddressStatus.Rejected, check.Status);
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3", true)]
    [InlineData("1.2.4-beta", "1.2.3", true)]
    [InlineData("1.2.3+abc", "1.2.3", true)]
    [InlineData("1.2.2", "1.2.3", false)]
    [InlineData("0.9.9", "1.0.0", false)]
    [InlineData("kaputt", "1.0.0", false)]
    public void IsSupported_Versionen_VergleichtMajorMinorPatch(string app, string minimum, bool expected)
    {
        Assert.Equal(expected, AppVersionRules.IsSupported(app, minimum));
    }
}
