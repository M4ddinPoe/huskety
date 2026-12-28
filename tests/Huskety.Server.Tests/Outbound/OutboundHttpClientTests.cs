using System.Net;
using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Outbound;
using Huskety.Server.Infrastructure;
using Huskety.Server.Infrastructure.Outbound;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Outbound;

public sealed class OutboundHttpClientTests
{
    private static ServiceProvider CreateServices(string allow, FakeHostResolver resolver) =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton(new HusketySettings(
                "Host=unused", null, "UTC", [], NetworkListParser.Parse(allow, HusketySettingsReader.OutboundAllowKey)))
            .AddServerInfrastructure()
            .AddSingleton<IHostResolver>(resolver)
            .BuildServiceProvider();

    private static HttpClient CreateClient(ServiceProvider services) =>
        services.GetRequiredService<IHttpClientFactory>().CreateClient(OutboundHttp.ClientName);

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("169.254.169.254")]
    [InlineData("[::1]")]
    [InlineData("[fd00::1]")]
    [InlineData("[::ffff:127.0.0.1]")]
    public async Task GetAsync_InterneAdresse_LehntMitEigenerAusnahmeAb(string host)
    {
        using var services = CreateServices("", new FakeHostResolver());
        var client = CreateClient(services);

        await Assert.ThrowsAsync<OutboundBlockedException>(
            () => client.GetAsync(new Uri($"http://{host}:9/"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_NameMitInternerAdresse_LehntNachDerNamensaufloesungAb()
    {
        var resolver = new FakeHostResolver(("intern.example", ["10.0.0.1"]));
        using var services = CreateServices("", resolver);
        var client = CreateClient(services);

        await Assert.ThrowsAsync<OutboundBlockedException>(
            () => client.GetAsync(new Uri("http://intern.example/"), TestContext.Current.CancellationToken));
        Assert.Equal(1, resolver.Calls);
    }

    [Fact]
    public async Task GetAsync_NameMitOeffentlicherUndInternerAdresse_LehntAb()
    {
        var resolver = new FakeHostResolver(("gemischt.example", ["93.184.215.14", "fd00::1"]));
        using var services = CreateServices("", resolver);
        var client = CreateClient(services);

        await Assert.ThrowsAsync<OutboundBlockedException>(
            () => client.GetAsync(new Uri("http://gemischt.example/"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_FreigegebeneAdresse_WirdErreicht()
    {
        await using var server = new OneShotHttpServer("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok");
        using var services = CreateServices("127.0.0.1", new FakeHostResolver());
        var client = CreateClient(services);

        var body = await client.GetStringAsync(server.Address, TestContext.Current.CancellationToken);

        Assert.Equal("ok", body);
    }

    [Fact]
    public async Task GetAsync_FreigegebenerNameMitInternerAdresse_WirdErreicht()
    {
        await using var server = new OneShotHttpServer("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");
        var resolver = new FakeHostResolver(("ntfy.intern", ["127.0.0.1"]));
        using var services = CreateServices("127.0.0.0/8", resolver);
        var client = CreateClient(services);
        var address = new UriBuilder(server.Address) { Host = "ntfy.intern" }.Uri;

        using var response = await client.GetAsync(address, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetAsync_Weiterleitung_WirdNichtVerfolgt()
    {
        await using var server = new OneShotHttpServer(
            "HTTP/1.1 302 Found\r\nLocation: http://10.0.0.1/\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        using var services = CreateServices("127.0.0.1", new FakeHostResolver());
        var client = CreateClient(services);

        using var response = await client.GetAsync(server.Address, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal(new Uri("http://10.0.0.1/"), response.Headers.Location);
    }

    [Fact]
    public void CreateClient_Outbound_HatZeitlimitVonSechzigSekunden()
    {
        using var services = CreateServices("", new FakeHostResolver());

        Assert.Equal(TimeSpan.FromSeconds(60), CreateClient(services).Timeout);
    }
}
