using System.Globalization;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.App.Tests.Account;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

/// <summary>US-410: Nach dem Abmelden sind keine Daten des Kontos und keine geplanten Erinnerungen mehr auf dem Geraet.</summary>
public sealed class SignOutTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-0000000000aa");

    private static readonly string[] _tables =
    [
        "Folders", "TodoLists", "TodoTasks", "Steps", "ListMembers",
        "sync_pending", "sync_rejected", "sync_state", "note_version_counts", "shown_reminders",
    ];

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncApi _syncApi = new();
    private readonly FakeAccountApi _accountApi = new();
    private readonly FakeSecretStore _secrets = new();
    private readonly FakeAccountSettings _settings = new();
    private readonly AccountService _account;

    public SignOutTests()
    {
        _account = new AccountService(_accountApi, _settings, _secrets, new FakeHostResolver(), new FakeAppVersion("0.1.0"));
        _account.SignInAsync(new SignInRequest("https://huskety.example.org", "anna", "geheimes-passwort", "Laptop", false), _sync.Token)
            .GetAwaiter().GetResult();
    }

    public void Dispose() => _sync.Dispose();

    private SyncService Create() => new(_account, _syncApi, _sync.Store, new FakeDeviceId(_own), _account, _sync.Clock);

    /// <summary>Ein Konto mit Ordner, Liste, Aufgabe samt Notiz und Erinnerung, abgeglichen.</summary>
    private async Task<TodoTask> FillAsync(SyncService service)
    {
        var now = _sync.Clock.GetUtcNow();
        await _sync.Lists.SaveAsync(TodoList.CreateInbox(LocalUser.Id, _sync.Clock), _sync.Token);
        await _sync.Folders.SaveAsync(Folder.Create("Privat", 0, _sync.Clock), _sync.Token);
        var list = TodoList.Create("Einkauf", 0, _sync.Clock);
        await _sync.Lists.SaveAsync(list, _sync.Token);
        var task = TodoTask.Create(list.Id, "Milch", 0, _sync.Clock)
            .SetNote("Laktosefrei", now)
            .SetReminder(new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Unspecified), now);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await service.AdoptLocalAsync(_sync.Token);
        return task;
    }

    private async Task<long> CountRowsAsync()
    {
        long total = 0;
        foreach (var table in _tables)
        {
            total += await ScalarAsync($"SELECT COUNT(*) FROM {table}");
        }

        return total;
    }

    /// <summary>Geplante Erinnerungen ergeben sich aus den Aufgaben mit Zeitpunkt; ohne sie plant kein Geraet einen Alarm.</summary>
    private Task<long> CountRemindersAsync() => ScalarAsync("SELECT COUNT(*) FROM TodoTasks WHERE ReminderAt IS NOT NULL");

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = await _sync.Connections.OpenAsync(_sync.Token);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(await command.ExecuteScalarAsync(_sync.Token), CultureInfo.InvariantCulture);
    }

    [Fact]
    public async Task SignOutAsync_AngemeldetMitDaten_LoeschtAlleDatenUndDasToken()
    {
        using var service = Create();
        await FillAsync(service);
        Assert.Equal(1, await CountRemindersAsync());

        await service.SignOutAsync(_sync.Token);

        Assert.Equal(0, await CountRowsAsync());
        Assert.Equal(0, await CountRemindersAsync());
        Assert.Empty(_secrets.Values);
        Assert.Equal(1, _accountApi.Logouts);
        Assert.Equal(AccountState.LocalOnly, _account.State);
        Assert.Equal(SyncStatus.Initial, service.Status);
    }

    [Fact]
    public async Task SignOutAsync_OhneVerbindung_LoeschtDatenUndTokenNurLokal()
    {
        using var service = Create();
        await FillAsync(service);
        _accountApi.LogoutFailure = ApiFailure.Network;

        await service.SignOutAsync(_sync.Token);

        Assert.Equal(0, await CountRowsAsync());
        Assert.Empty(_secrets.Values);
        Assert.Equal(AccountState.LocalOnly, _account.State);
    }

    [Fact]
    public async Task SignOutAsync_Abgemeldet_LaedtDieAnsichtenNeuUndGleichtNichtMehrAb()
    {
        using var service = Create();
        await FillAsync(service);
        var pushes = _syncApi.Pushes.Count;
        var pulls = _syncApi.Pulls.Count;
        var reloads = 0;
        service.RemoteChangesApplied += (_, _) => reloads++;

        await service.SignOutAsync(_sync.Token);
        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(1, reloads);
        Assert.Equal(pushes, _syncApi.Pushes.Count);
        Assert.Equal(pulls, _syncApi.Pulls.Count);
    }

    [Fact]
    public async Task SignOutAsync_LoeschenScheitert_BehaeltDatenUndBleibtAngemeldet()
    {
        using var service = Create();
        var task = await FillAsync(service);
        // Mitten im Loeschen (nach den Schritten) fehlt eine Tabelle: Die Transaktion muss alles zuruecknehmen.
        await ScalarAsync("DROP TABLE ListMembers");

        await Assert.ThrowsAnyAsync<Exception>(() => service.SignOutAsync(_sync.Token));

        Assert.NotNull(await _sync.Tasks.FindAsync(task.Id, _sync.Token));
        Assert.NotEmpty(_secrets.Values);
        Assert.Equal(0, _accountApi.Logouts);
        Assert.Equal(AccountState.SignedIn, _account.State);
    }

    [Fact]
    public async Task CountUnsentAsync_AusstehendeUndAbgelehnteAenderungen_ZaehltBeide()
    {
        using var service = Create();
        var task = await FillAsync(service);
        Assert.Equal(0, await service.CountUnsentAsync(_sync.Token));
        _syncApi.OnPush = request => new ApiResult<PushResponse>(
            new PushResponse(request.Changes.Select(change => new ChangeResult(change.ChangeId, SyncKinds.Rejected, "validation")).ToList()),
            ApiFailure.None);
        await _sync.Tasks.SaveAsync(task.Rename("Hafermilch", _sync.Clock.GetUtcNow()), _sync.Token);
        await service.SyncNowAsync(_sync.Token);
        await _sync.Tasks.SaveAsync((await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.SetNote("Bio", _sync.Clock.GetUtcNow()), _sync.Token);

        var unsent = await service.CountUnsentAsync(_sync.Token);

        Assert.Equal(2, unsent);
    }

    [Fact]
    public async Task SignOutAsync_NeuesKontoDanach_FragtNichtNachLokalenAufgaben()
    {
        using var service = Create();
        await FillAsync(service);
        await service.SignOutAsync(_sync.Token);
        await _account.SignInAsync(new SignInRequest("https://huskety.example.org", "ben", "geheimes-passwort", "Laptop", false), _sync.Token);

        await service.SyncNowAsync(_sync.Token);

        Assert.Null(service.Status.LocalTasks);
        Assert.Equal(SyncState.Synced, service.Status.State);
    }
}
