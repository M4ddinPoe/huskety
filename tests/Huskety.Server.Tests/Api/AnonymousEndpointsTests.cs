using System.Net;
using System.Text.RegularExpressions;
using Huskety.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Api;

/// <summary>Jeder registrierte Endpunkt verlangt Anmeldung, ausser den abschliessenden Ausnahmen aus CLAUDE.md und docs/festlegungen.md.</summary>
public sealed partial class AnonymousEndpointsTests
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static readonly HashSet<string> _anonymous = new(StringComparer.OrdinalIgnoreCase)
    {
        $"POST {ApiRoutes.Login}",
        $"GET {ApiRoutes.SetupStatus}",
        $"POST {ApiRoutes.Setup}",
        $"GET {ApiRoutes.Info}",
        $"GET {ApiRoutes.OpenApi}",
        "GET /health",
        "GET /admin/login",
        "POST /admin/login",
    };

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();

    private static List<(string Method, string Path)> Registered(IServiceProvider services) =>
        [.. services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => MethodsOf(endpoint).Select(method => (method, RoutePath(endpoint))))
            .Distinct()];

    // Razor-Pages-Endpunkte tragen kein HttpMethodMetadata, ihre Handler (OnGet/OnPost) werden erst zur
    // Laufzeit nach Methode gewaehlt. Ohne Metadaten pruefen wir deshalb GET und POST.
    private static IEnumerable<string> MethodsOf(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET", "POST"];

    private static string RoutePath(RouteEndpoint endpoint) =>
        RouteParameter().Replace("/" + endpoint.RoutePattern.RawText?.TrimStart('/'), Guid.NewGuid().ToString());

    [Fact]
    public async Task Endpunkte_OhneToken_LiefernAusserBeiDenAusnahmen401()
    {
        await using var factory = new TestServerFactory("Host=localhost;Database=unused");
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var endpoints = Registered(factory.Services);
        var failures = new List<string>();

        foreach (var (method, path) in endpoints.Where(e => !_anonymous.Contains($"{e.Method} {e.Path}")))
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            var response = await client.SendAsync(request, _ct);
            if (!IsRefused(response))
            {
                failures.Add($"{method} {path} -> {(int)response.StatusCode}");
            }
        }

        Assert.NotEmpty(endpoints);
        Assert.Empty(failures);
    }

    // Die API antwortet mit 401, die Verwaltungsseiten leiten auf die Anmeldeseite um.
    private static bool IsRefused(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.Unauthorized
        || (response.StatusCode == HttpStatusCode.Redirect
            && response.Headers.Location?.ToString().Contains("/admin/login", StringComparison.OrdinalIgnoreCase) == true);
}
