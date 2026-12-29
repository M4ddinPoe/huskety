using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.App.Resources;
using Huskety.App.Tests.Persistence;
using Huskety.App.ViewModels.Sync;

namespace Huskety.App.Tests.Sync;

public sealed class SyncIndicatorViewModelTests : IDisposable
{
    private readonly FakeSyncService _sync = new();
    private readonly FakeAccount _account = new();
    private readonly TestClock _clock = new();
    private readonly SyncIndicatorViewModel _viewModel;

    public SyncIndicatorViewModelTests()
    {
        _viewModel = new SyncIndicatorViewModel(_sync, _account, _clock);
    }

    public void Dispose() => _viewModel.Dispose();

    [Fact]
    public void IsVisible_OhneKonto_IstFalsch()
    {
        _account.Change(AccountState.LocalOnly);

        Assert.False(_viewModel.IsVisible);
    }

    [Theory]
    [InlineData(SyncState.Synced, true, false, false)]
    [InlineData(SyncState.Pending, false, true, false)]
    [InlineData(SyncState.Error, false, false, true)]
    public void Zustand_JederStand_ZeigtGenauEinSymbol(SyncState state, bool synced, bool pending, bool error)
    {
        _sync.Set(new SyncStatus(state, false, null, state == SyncState.Error ? SyncErrorKind.Network : SyncErrorKind.None));

        Assert.Equal((synced, pending, error), (_viewModel.IsSynced, _viewModel.IsPending, _viewModel.IsError));
    }

    [Fact]
    public void StateText_ProZustandVerschieden()
    {
        var texts = new List<string>();
        foreach (var state in Enum.GetValues<SyncState>())
        {
            _sync.Set(new SyncStatus(state, false, null, SyncErrorKind.None));
            texts.Add(_viewModel.StateText);
        }

        Assert.Equal(texts.Count, texts.Distinct().Count());
    }

    [Fact]
    public void ErrorText_Netzfehler_IstUebersetztUndSichtbar()
    {
        _sync.Set(new SyncStatus(SyncState.Error, false, null, SyncErrorKind.Network));

        Assert.True(_viewModel.HasError);
        Assert.Equal(Strings.SyncErrorNetwork, _viewModel.ErrorText);
    }

    [Fact]
    public void Zustand_AbgelaufeneAnmeldung_ZeigtFehlerMitHinweis()
    {
        _account.Change(AccountState.SessionExpired);

        Assert.True(_viewModel.IsError);
        Assert.Equal(Strings.SyncErrorSession, _viewModel.ErrorText);
    }

    [Fact]
    public void LastSyncText_VorDreiMinuten_ZeigtRelativUndAbsolut()
    {
        var last = _clock.GetUtcNow();
        _clock.Advance(TimeSpan.FromMinutes(3));
        _sync.Set(new SyncStatus(SyncState.Synced, false, last, SyncErrorKind.None));

        Assert.Contains(Strings.Format(nameof(Strings.SyncAgoMinutes), 3), _viewModel.LastSyncText);
        Assert.Contains(last.ToString("t", System.Globalization.CultureInfo.CurrentCulture), _viewModel.LastSyncText);
    }

    [Fact]
    public void LastSyncText_NochNieAbgeglichen_SagtEs()
    {
        Assert.Equal(Strings.SyncNever, _viewModel.LastSyncText);
    }

    [Fact]
    public void SyncNowCommand_WaehrendEinesAbgleichs_IstGesperrt()
    {
        _sync.Set(new SyncStatus(SyncState.Pending, true, null, SyncErrorKind.None));

        Assert.False(_viewModel.SyncNowCommand.CanExecute(null));
    }

    [Fact]
    public async Task SyncNowCommand_Ausfuehren_GleichtAb()
    {
        await _viewModel.SyncNowCommand.ExecuteAsync(null);

        Assert.Equal(1, _sync.Runs);
    }

    [Fact]
    public void Discarded_AutomatischVerworfen_ZeigtHinweisMitFeldUndGrundBisZumSchliessen()
    {
        _sync.Discard(new SyncRejection("task", Guid.NewGuid(), "title", "purged"));

        Assert.True(_viewModel.HasNotice);
        Assert.Contains(Strings.SyncFieldTitle, _viewModel.NoticeText);
        Assert.Contains(Strings.SyncReasonGone, _viewModel.NoticeText);
        _viewModel.DismissNoticeCommand.Execute(null);
        Assert.False(_viewModel.HasNotice);
    }

    [Fact]
    public void Unsynced_AbgelehnteAenderung_BleibtDauerhaftSichtbarBisZurEntscheidung()
    {
        var rejection = new SyncRejection("task", Guid.NewGuid(), "title", "invalidValue");
        _sync.Unsynced = [rejection];

        _sync.Set(new SyncStatus(SyncState.Synced, false, null, SyncErrorKind.None, 1));

        Assert.True(_viewModel.HasUnsynced);
        Assert.Contains(Strings.SyncFieldTitle, Assert.Single(_viewModel.Unsynced).Text);
        Assert.False(_viewModel.HasNotice);
    }

    [Fact]
    public async Task Unsynced_ErneutSendenUndVerwerfen_RufenDenDienstAufUndAktualisierenDieListe()
    {
        var rejection = new SyncRejection("task", Guid.NewGuid(), "title", "invalidValue");
        _sync.Unsynced = [rejection, rejection with { Field = "note" }];
        _sync.Set(new SyncStatus(SyncState.Synced, false, null, SyncErrorKind.None, 2));

        var items = _viewModel.Unsynced;

        await items[0].RetryCommand.ExecuteAsync(null);
        await items[1].DiscardCommand.ExecuteAsync(null);

        Assert.Equal([rejection], _sync.Retried);
        Assert.Equal(["note"], _sync.DiscardedByUser.Select(item => item.Field));
        Assert.False(_viewModel.HasUnsynced);
    }
}

internal sealed class FakeSyncService : ISyncService
{
    public SyncStatus Status { get; private set; } = SyncStatus.Initial;

    public int Runs { get; private set; }

    public event EventHandler? StatusChanged;

    public event EventHandler<IReadOnlyList<SyncRejection>>? Discarded;

    public event EventHandler? RemoteChangesApplied;

    public List<SyncRejection> Unsynced { get; set; } = [];

    public List<SyncRejection> Retried { get; } = [];

    public List<SyncRejection> DiscardedByUser { get; } = [];

    public void Set(SyncStatus status)
    {
        Status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Discard(SyncRejection rejection) => Discarded?.Invoke(this, [rejection]);

    public void ApplyRemote() => RemoteChangesApplied?.Invoke(this, EventArgs.Empty);


    public Task<IReadOnlyList<SyncRejection>> GetUnsyncedAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SyncRejection>>(Unsynced.ToList());

    public Task RetryAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        Retried.Add(rejection);
        Unsynced.Remove(rejection);
        return Task.CompletedTask;
    }

    public Task DiscardAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        DiscardedByUser.Add(rejection);
        Unsynced.Remove(rejection);
        return Task.CompletedTask;
    }

    public int Adopted { get; private set; }

    public int DiscardedLocal { get; private set; }

    public Task AdoptLocalAsync(CancellationToken cancellationToken)
    {
        Adopted++;
        return Task.CompletedTask;
    }

    public Task DiscardLocalAsync(CancellationToken cancellationToken)
    {
        DiscardedLocal++;
        return Task.CompletedTask;
    }

    /// <summary>Ersetzt den Abgleich, etwa durch einen Abbruch.</summary>
    public Func<CancellationToken, Task>? OnSyncNow { get; set; }

    public Task SyncNowAsync(CancellationToken cancellationToken)
    {
        Runs++;
        return OnSyncNow?.Invoke(cancellationToken) ?? Task.CompletedTask;
    }

    /// <summary>Wie <see cref="SyncNowAsync"/>; gezaehlt in <see cref="Runs"/>.</summary>
    public Task SyncAndWaitAsync(CancellationToken cancellationToken) => SyncNowAsync(cancellationToken);

    public Task RefreshStatusAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
