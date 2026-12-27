using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huskety.Server.Tests;

/// <summary>Bedient die Verwaltungsseite wie ein Browser: Cookies, Antiforgery-Token, keine automatischen Weiterleitungen.</summary>
internal sealed partial class AdminWebClient : IDisposable
{
    private readonly HttpClient _client;

    public AdminWebClient(TestServerFactory factory) =>
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });

    public Task<HttpResponseMessage> GetAsync(string url) => _client.GetAsync(url, TestContext.Current.CancellationToken);

    public async Task<string> GetHtmlAsync(string url)
    {
        using var response = await GetAsync(url);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Holt zuerst ein Antiforgery-Token von <paramref name="tokenPage"/> und sendet dann das Formular.</summary>
    public async Task<HttpResponseMessage> PostAsync(string tokenPage, string url, params (string Name, string Value)[] fields)
    {
        var token = TokenFrom(await GetHtmlAsync(tokenPage));
        return await PostWithTokenAsync(url, token, fields);
    }

    public Task<HttpResponseMessage> PostWithTokenAsync(string url, string? token, params (string Name, string Value)[] fields)
    {
        var form = fields.Select(field => new KeyValuePair<string, string>(field.Name, field.Value)).ToList();
        if (token is not null)
        {
            form.Add(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        }

        return _client.PostAsync(url, new FormUrlEncodedContent(form), TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> LoginAsync(string userName, string password) =>
        await PostAsync("/admin/login", "/admin/login", ("UserName", userName), ("Password", password));

    public static string TokenFrom(string html) => TokenPattern().Match(html).Groups[1].Value;

    public static string? OneTimePasswordFrom(string html)
    {
        var match = SecretPattern().Match(html);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static Guid AccountIdFrom(string html, string userName)
    {
        var row = Regex.Match(html, $"<td>{Regex.Escape(userName)}</td>.*?id=([0-9a-fA-F-]{{36}})", RegexOptions.Singleline);
        return Guid.Parse(row.Groups[1].Value);
    }

    public static bool IsRedirectTo(HttpResponseMessage response, string pathPrefix) =>
        response.StatusCode == HttpStatusCode.Redirect
        && response.Headers.Location is { } location
        && (location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString)
            .StartsWith(pathPrefix, StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _client.Dispose();

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    [GeneratedRegex("class=\"secret\">([^<]+)<")]
    private static partial Regex SecretPattern();
}
