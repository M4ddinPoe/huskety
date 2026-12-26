using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPushConcurrencyTests(PostgresFixture postgres)
{
    private const int _rounds = 20;
    private const int _changesPerPush = 20;

    [Fact]
    public async Task Push_GleichzeitigMitAnlegenUeberRest_BlockiertSichNichtGegenseitig()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        for (var round = 0; round < _rounds; round++)
        {
            var push = server.Anna.PushRawAsync("geraet-a", NewTasks());
            var creates = Enumerable.Range(0, 4).Select(_ => CreateFolderAsync(server.Anna)).ToList();

            Assert.Equal(HttpStatusCode.OK, (await push).StatusCode);
            Assert.All(await Task.WhenAll(creates), response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        }
    }

    private static SyncChange[] NewTasks() =>
        [.. Enumerable.Range(0, _changesPerPush).Select(number => TaskChange(Guid.CreateVersion7(), "title", $"Aufgabe {number}"))];

    private static Task<HttpResponseMessage> CreateFolderAsync(HttpClient client) =>
        client.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, "Ordner", null), TestContext.Current.CancellationToken);
}
