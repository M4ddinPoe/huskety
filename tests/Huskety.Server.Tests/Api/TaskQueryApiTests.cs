using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class TaskQueryApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static readonly TimeProvider _clock = new FixedTimeProvider();

    private static string Today => Offset(0);

    private static string Offset(int days) => _clock.GetUtcNow().UtcDateTime.AddDays(days).ToString("yyyy-MM-dd");

    private static async Task<TaskResponse> AddAsync(HttpClient client, string title, string? due, bool done = false, string? time = null)
    {
        var request = new CreateTaskRequest(null, null, title, null, due, time, null, done, null);
        return await client.PostAsJsonAsync(ApiRoutes.Tasks, request, _ct).ReadAsync<TaskResponse>();
    }

    private static async Task<string[]> TitlesAsync(HttpClient client, string query)
    {
        var page = await client.GetApiAsync($"{ApiRoutes.Tasks}{query}").ReadAsync<Page<TaskResponse>>();
        return page.Items.Select(task => task.Title).Order().ToArray();
    }

    [Fact]
    public async Task Get_DueToday_LiefertHeuteUndUeberfaelligeOffeneAufgaben()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        await AddAsync(server.Anna, "gestern", Offset(-1));
        await AddAsync(server.Anna, "heute", Today);
        await AddAsync(server.Anna, "morgen", Offset(1));
        await AddAsync(server.Anna, "erledigt", Offset(-1), done: true);
        await AddAsync(server.Anna, "ohne", null);

        Assert.Equal(["gestern", "heute"], await TitlesAsync(server.Anna, "?due=today"));
    }

    [Fact]
    public async Task Get_DueOverdue_LiefertNurUeberfaelligeOhneHeutigeOhneUhrzeit()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        await AddAsync(server.Anna, "gestern", Offset(-1));
        await AddAsync(server.Anna, "heute ohne Zeit", Today);
        await AddAsync(server.Anna, "heute Mitternacht", Today, time: "00:00");
        await AddAsync(server.Anna, "heute spaet", Today, time: "23:59");

        var titles = await TitlesAsync(server.Anna, "?due=overdue");

        Assert.Contains("gestern", titles);
        Assert.Contains("heute Mitternacht", titles);
        Assert.DoesNotContain("heute ohne Zeit", titles);
        Assert.DoesNotContain("heute spaet", titles);
    }

    [Fact]
    public async Task Get_DueToday_RechnetInDerZeitzoneDesKontos()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        const string zone = "Pacific/Kiritimati";
        var localToday = TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(zone)).Date;
        await server.Anna.PatchJsonAsync(ApiRoutes.Account, $$"""{"timeZone":"{{zone}}"}""");
        await AddAsync(server.Anna, "lokal heute", localToday.ToString("yyyy-MM-dd"));
        await AddAsync(server.Anna, "lokal morgen", localToday.AddDays(1).ToString("yyyy-MM-dd"));

        var titles = await TitlesAsync(server.Anna, "?due=today");

        Assert.Equal(["lokal heute"], titles);
    }

    [Fact]
    public async Task Get_FilterListeUndEingang_TrenntAufgabenNachListe()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var list = await server.Anna.NewListAsync("Liste");
        await server.Anna.NewTaskAsync("in Liste", list.Id);
        await server.Anna.NewTaskAsync("im Eingang");

        Assert.Equal(["in Liste"], await TitlesAsync(server.Anna, $"?list={list.Id}"));
        Assert.Equal(["im Eingang"], await TitlesAsync(server.Anna, "?list=inbox"));
        Assert.Equal(["im Eingang", "in Liste"], await TitlesAsync(server.Anna, string.Empty));
    }

    [Theory]
    [InlineData("?due=morgen")]
    [InlineData("?list=keine-id")]
    [InlineData("?limit=0")]
    [InlineData("?cursor=%25%25")]
    public async Task Get_UngueltigeAbfrage_LiefertBadRequest(string query)
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);

        var response = await server.Anna.GetApiAsync($"{ApiRoutes.Tasks}{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Get_MitCursor_BlaettertDurchAlleAufgabenOhneDoppelte()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        for (var index = 0; index < 5; index++)
        {
            await server.Anna.NewTaskAsync($"Aufgabe {index}");
        }

        var seen = new List<Guid>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = await server.Anna.GetApiAsync($"{ApiRoutes.Tasks}?limit=2" + (cursor is null ? string.Empty : $"&cursor={cursor}"))
                .ReadAsync<Page<TaskResponse>>();
            seen.AddRange(page.Items.Select(task => task.Id));
            cursor = page.NextCursor;
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(3, pages);
        Assert.Equal(5, seen.Distinct().Count());
    }

    [Fact]
    public async Task Get_LimitUeber500_WirdAuf500Begrenzt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        await server.Anna.NewTaskAsync("Eins");

        var response = await server.Anna.GetApiAsync($"{ApiRoutes.Tasks}?limit=100000");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null((await response.ReadAsync<Page<TaskResponse>>()).NextCursor);
    }
}
