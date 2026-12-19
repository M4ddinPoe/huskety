using System.Net;
using System.Text;

namespace Huskety.Poc.Handwriting.Tests;

/// <summary>Beantwortet jede Anfrage mit der naechsten vorbereiteten Antwort (HTTP 200).</summary>
internal sealed class StubHttpMessageHandler(params string[] bodies) : HttpMessageHandler
{
    private readonly Queue<string> _bodies = new(bodies);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(_bodies.Dequeue(), Encoding.UTF8, "application/json"),
        });
}
