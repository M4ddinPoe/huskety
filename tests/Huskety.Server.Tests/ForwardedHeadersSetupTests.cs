using System.Net;
using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Huskety.Server.Tests;

public sealed class ForwardedHeadersSetupTests
{
    private const string _client = "203.0.113.7";

    private static DefaultHttpContext Forward(string trustedProxies, string remoteAddress)
    {
        var settings = new HusketySettings(
            "unused", null, "UTC", NetworkListParser.Parse(trustedProxies, HusketySettingsReader.TrustedProxiesKey), []);
        var options = new ForwardedHeadersOptions();
        new ForwardedHeadersSetup(settings).Configure(options);
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
        context.Request.Scheme = "http";
        context.Request.Headers["X-Forwarded-For"] = _client;
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options))
            .ApplyForwarders(context);
        return context;
    }

    [Theory]
    [InlineData("172.30.0.1", "172.30.0.1")]
    [InlineData("172.30.0.0/24", "172.30.0.9")]
    public void Configure_AnfrageVomVertrautenProxy_UebernimmtDieHeader(string trustedProxies, string remoteAddress)
    {
        var context = Forward(trustedProxies, remoteAddress);

        Assert.Equal(_client, context.Connection.RemoteIpAddress?.ToString());
        Assert.Equal("https", context.Request.Scheme);
    }

    [Theory]
    [InlineData("172.30.0.1", "172.30.0.2")]
    [InlineData("172.30.0.1", "127.0.0.1")]
    [InlineData("", "127.0.0.1")]
    public void Configure_AnfrageVonAndererAdresse_IgnoriertDieHeader(string trustedProxies, string remoteAddress)
    {
        var context = Forward(trustedProxies, remoteAddress);

        Assert.Equal(remoteAddress, context.Connection.RemoteIpAddress?.ToString());
        Assert.Equal("http", context.Request.Scheme);
    }
}
