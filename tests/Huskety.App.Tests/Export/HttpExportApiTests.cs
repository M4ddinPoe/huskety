using System.Net;
using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Export;

public sealed class HttpExportApiTests
{
    private const string _export = """
        {"format":"huskety-export","formatVersion":1,"exportedAt":"2026-12-24T11:00:00Z","folders":[],
         "lists":[{"id":"0190f0a0-0000-7000-8000-000000000001","name":"Inbox","isInbox":true,"folderId":null,"color":null,
           "icon":null,"sortMode":"manual","sortOrder":0,"createdAt":"2026-12-24T11:00:00Z","updatedAt":"2026-12-24T11:00:00Z"}],
         "tasks":[]}
        """;

    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly List<(HttpMethod Method, string Path, string? Authorization)> _requests = [];

    [Fact]
    public async Task ExportAsync_Erfolg_LiestExportMitToken()
    {
        var api = Create(HttpStatusCode.OK, _export);

        var result = await api.ExportAsync(_server, "token", _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(("huskety-export", 1), (result.Value!.Export.Format, result.Value.Export.FormatVersion));
        Assert.Equal(DateTimeKind.Utc, result.Value.Export.ExportedAt.Kind);
        Assert.True(Assert.Single(result.Value.Export.Lists).IsInbox);
        Assert.Equal("huskety-export-2026-12-25.json", result.Value.FileName);
        Assert.Equal((HttpMethod.Get, ApiRoutes.Export, "Bearer token"), Assert.Single(_requests));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ApiFailure.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, ApiFailure.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError, ApiFailure.Other)]
    public async Task ExportAsync_Fehler_WirdUebersetzt(HttpStatusCode status, ApiFailure expected)
    {
        var api = Create(status, "{}");

        var result = await api.ExportAsync(_server, "token", _ct);

        Assert.Equal(expected, result.Failure);
    }

    private HttpAccountApi Create(HttpStatusCode status, string json) => new(new HttpClient(new StubHandler(_requests, status, json)));

    private sealed class StubHandler(
        List<(HttpMethod Method, string Path, string? Authorization)> requests, HttpStatusCode status, string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requests.Add((request.Method, request.RequestUri!.AbsolutePath, request.Headers.Authorization?.ToString()));
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            content.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment")
            {
                FileName = "huskety-export-2026-12-25.json",
            };
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        }
    }
}
