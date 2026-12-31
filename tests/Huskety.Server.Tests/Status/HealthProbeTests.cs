using System.Net;
using System.Net.Sockets;
using Huskety.Server.Api.Composition;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Huskety.Server.Tests.Status;

/// <summary><c>--health-check</c> gegen einen laufenden (WireMock auf 127.0.0.1) und einen nicht laufenden Server.</summary>
public sealed class HealthProbeTests
{
    private static Uri HealthOf(WireMockServer server) => new($"http://127.0.0.1:{server.Port}/health");

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    [Theory]
    [InlineData(200, 0)]
    [InlineData(503, 1)]
    [InlineData(500, 1)]
    public async Task RunAsync_LaufenderServer_EndetJeNachStatus(int status, int expected)
    {
        using var server = WireMockServer.Start();
        server.Given(Request.Create().WithPath("/health").UsingGet()).RespondWith(Response.Create().WithStatusCode(status));

        var exitCode = await HealthProbe.RunAsync(HealthOf(server));

        Assert.Equal(expected, exitCode);
    }

    [Fact]
    public async Task RunAsync_KeinServerAufDemPort_EndetMit1()
    {
        var exitCode = await HealthProbe.RunAsync(new Uri($"http://127.0.0.1:{FreePort()}/health"));

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void IsRequested_NurMitDemSchalter_IstWahr()
    {
        Assert.True(HealthProbe.IsRequested(["--health-check"]));
        Assert.False(HealthProbe.IsRequested([]));
        Assert.False(HealthProbe.IsRequested(["--urls", "http://+:8080"]));
    }

    [Fact]
    public void DefaultAddress_IstDerEigeneServerAufPort8080()
    {
        Assert.Equal("http://127.0.0.1:8080/health", HealthProbe.DefaultAddress.ToString());
    }
}
