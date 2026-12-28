using System.Net;
using Huskety.Server.Application.Setup;

namespace Huskety.Server.Tests;

public sealed class SetupSourceKeyTests
{
    [Theory]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    [InlineData("203.0.113.10", "203.0.113.10")]
    [InlineData("::ffff:203.0.113.10", "203.0.113.10")]
    public void Of_Adresse_FasstIpv6AufVierundsechzigBitZusammen(string address, string expected)
    {
        Assert.Equal(expected, SetupSourceKey.Of(IPAddress.Parse(address)));
    }

    [Fact]
    public void Of_OhneAdresse_LiefertUnknown()
    {
        Assert.Equal("unknown", SetupSourceKey.Of(null));
    }
}
