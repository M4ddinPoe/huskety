using System.Net.Http.Headers;
using System.Text.Json;
using Huskety.Contracts;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Huskety.Server.Tests.Api;

/// <summary>Helfer fuer POST /api/v1/scan: Formular senden und einen KI-Ersatz mit einer Chat Completion antworten lassen.</summary>
internal static class ScanKit
{
    public const string ChatPath = "/v1/chat/completions";

    public static readonly Dictionary<string, string?> AllowLoopback = new() { ["HUSKETY_OUTBOUND_ALLOW"] = "127.0.0.1" };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string BaseUrl(this WireMockServer ai) => $"http://127.0.0.1:{ai.Port}/v1";

    public static async Task<HttpResponseMessage> ScanAsync(
        this HttpClient client, byte[] image, string field = "image", string mediaType = "image/png")
    {
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(image);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        form.Add(content, field, "zettel.png");
        return await client.PostAsync(ApiRoutes.Scan, form, Ct);
    }

    /// <summary>Antwortet auf die Chat Completion mit <paramref name="content"/> als Text der Nachricht.</summary>
    public static void AnswerChat(this WireMockServer ai, string content) =>
        ai.AnswerChatRaw(JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } }));

    public static void AnswerChatRaw(this WireMockServer ai, string body, int status = 200) =>
        ai.Given(Request.Create().WithPath(ChatPath).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));
}
