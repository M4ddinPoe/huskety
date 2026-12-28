using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Notes;
using Huskety.App.Tests.Sync;

namespace Huskety.App.Tests.Notes;

public sealed class NoteVersionServiceTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeNoteVersionApi _api = new();
    private readonly FakeNoteVersionCounts _counts = new();
    private readonly FakeSyncService _sync = new();
    private readonly NoteVersionService _service;

    public NoteVersionServiceTests() => _service = new NoteVersionService(_credentials, _api, _counts, _sync);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CountAsync_LiestLokaleZahl()
    {
        _counts.Count = 3;

        Assert.Equal(3, await _service.CountAsync(Guid.CreateVersion7(), Token));
    }

    [Fact]
    public async Task ListAsync_Erfolg_LiefertNeuesteZuerst()
    {
        _api.Versions.Add(FakeNoteVersionApi.Version("alt", _now.AddHours(-2)));
        _api.Versions.Add(FakeNoteVersionApi.Version("neu", _now, null));

        var result = await _service.ListAsync(Guid.CreateVersion7(), Token);

        Assert.Equal(NoteVersionStatus.Ok, result.Status);
        Assert.Equal(["neu", "alt"], result.Versions.Select(version => version.Text));
        Assert.Null(result.Versions[0].DeviceName);
    }

    [Theory]
    [InlineData(ApiFailure.Network, NoteVersionStatus.Offline)]
    [InlineData(ApiFailure.NotFound, NoteVersionStatus.NotFound)]
    [InlineData(ApiFailure.Other, NoteVersionStatus.Failed)]
    public async Task ListAsync_Fehler_WirdUebersetzt(ApiFailure failure, NoteVersionStatus expected)
    {
        _api.ListFailure = failure;

        var result = await _service.ListAsync(Guid.CreateVersion7(), Token);

        Assert.Equal(expected, result.Status);
        Assert.Empty(result.Versions);
    }

    [Fact]
    public async Task ListAsync_OhneKonto_IstOffline()
    {
        _credentials.Available = false;

        Assert.Equal(NoteVersionStatus.Offline, (await _service.ListAsync(Guid.CreateVersion7(), Token)).Status);
    }

    [Fact]
    public async Task ListAsync_TokenAbgelehnt_LaesstAnmeldungAblaufen()
    {
        _api.ListFailure = ApiFailure.Unauthorized;

        var result = await _service.ListAsync(Guid.CreateVersion7(), Token);

        Assert.Equal(NoteVersionStatus.Offline, result.Status);
        Assert.True(_credentials.Expired);
    }

    [Fact]
    public async Task RestoreAsync_Erfolg_GleichtDavorUndDanachAb()
    {
        var task = Guid.CreateVersion7();
        var version = Guid.CreateVersion7();
        var runsAtRestore = -1;
        _api.OnRestore = () => runsAtRestore = _sync.Runs;

        var status = await _service.RestoreAsync(task, version, Token);

        Assert.Equal(NoteVersionStatus.Ok, status);
        Assert.Equal([(task, version)], _api.Restored);
        Assert.Equal(1, runsAtRestore);
        Assert.Equal(2, _sync.Runs);
    }

    [Fact]
    public async Task RestoreAsync_FassungAbgelaufen_MeldetNotFoundOhneAbgleichDanach()
    {
        _api.RestoreFailure = ApiFailure.NotFound;

        var status = await _service.RestoreAsync(Guid.CreateVersion7(), Guid.CreateVersion7(), Token);

        Assert.Equal(NoteVersionStatus.NotFound, status);
        Assert.Equal(1, _sync.Runs);
    }

    [Fact]
    public async Task RestoreAsync_OhneKonto_IstOffline()
    {
        _credentials.Available = false;

        var status = await _service.RestoreAsync(Guid.CreateVersion7(), Guid.CreateVersion7(), Token);

        Assert.Equal(NoteVersionStatus.Offline, status);
        Assert.Empty(_api.Restored);
    }
}
