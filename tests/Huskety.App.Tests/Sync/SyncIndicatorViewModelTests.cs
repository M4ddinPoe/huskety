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
    public void Rejected_AbgelehnteAenderung_ZeigtHinweisMitFeldUndGrundBisZumSchliessen()
    {
        _sync.Reject(new SyncRejection("task", Guid.NewGuid(), "title", "invalidValue"));

        Assert.True(_viewModel.HasNotice);
        Assert.Contains(Strings.SyncFieldTitle, _viewModel.NoticeText);
        Assert.Contains(Strings.SyncReasonInvalid, _viewModel.NoticeText);
        _viewModel.DismissNoticeCommand.Execute(null);
        Assert.False(_viewModel.HasNotice);
    }
}

internal sealed class FakeSyncService : ISyncService
{
    public SyncStatus Status { get; private set; } = SyncStatus.Initial;

    public int Runs { get; private set; }

    public event EventHandler? StatusChanged;

    public event EventHandler<IReadOnlyList<SyncRejection>>? Rejected;

    public void Set(SyncStatus status)
    {
        Status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Reject(SyncRejection rejection) => Rejected?.Invoke(this, [rejection]);

    public Task SyncNowAsync(CancellationToken cancellationToken)
    {
        Runs++;
        return Task.CompletedTask;
    }

    public Task RefreshStatusAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
