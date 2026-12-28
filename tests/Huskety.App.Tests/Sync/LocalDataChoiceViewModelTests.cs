using Huskety.App.Application.Sync;
using Huskety.App.Resources;
using Huskety.App.Tests.Persistence;
using Huskety.App.ViewModels.Sync;

namespace Huskety.App.Tests.Sync;

/// <summary>US-409: Die Wahl "uebernehmen" oder "verwerfen" unter dem Banner.</summary>
public sealed class LocalDataChoiceViewModelTests : IDisposable
{
    private readonly FakeSyncService _sync = new();
    private readonly SyncIndicatorViewModel _viewModel;

    public LocalDataChoiceViewModelTests()
    {
        _viewModel = new SyncIndicatorViewModel(_sync, new FakeAccount(), new TestClock());
    }

    public void Dispose() => _viewModel.Dispose();

    private void AwaitChoice(int tasks) =>
        _sync.Set(new SyncStatus(SyncState.Pending, false, null, SyncErrorKind.None, LocalTasks: tasks));

    [Fact]
    public void HasLocalChoice_OhneOffeneWahl_IstFalsch()
    {
        Assert.False(_viewModel.HasLocalChoice);
    }

    [Fact]
    public void LocalChoiceText_WahlOffen_NenntDieAnzahlDerAufgaben()
    {
        AwaitChoice(12);

        Assert.True(_viewModel.HasLocalChoice);
        Assert.Equal(Strings.Format(nameof(Strings.LocalDataMany), 12), _viewModel.LocalChoiceText);
        Assert.Contains("12", _viewModel.LocalChoiceText);
    }

    [Fact]
    public void LocalChoiceText_EineAufgabe_NutztDieEinzahl()
    {
        AwaitChoice(1);

        Assert.Equal(Strings.LocalDataOne, _viewModel.LocalChoiceText);
    }

    [Fact]
    public async Task AdoptLocalCommand_Ausfuehren_UebernimmtSofort()
    {
        AwaitChoice(3);

        await _viewModel.AdoptLocalCommand.ExecuteAsync(null);

        Assert.Equal(1, _sync.Adopted);
        Assert.Equal(0, _sync.DiscardedLocal);
    }

    [Fact]
    public void DiscardLocalCommand_OhneBestaetigung_VerwirftNichts()
    {
        AwaitChoice(3);

        _viewModel.DiscardLocalCommand.Execute(null);
        var confirming = _viewModel.IsConfirmingDiscardLocal;
        _viewModel.CancelDiscardLocalCommand.Execute(null);

        Assert.True(confirming);
        Assert.False(_viewModel.IsConfirmingDiscardLocal);
        Assert.Equal(0, _sync.DiscardedLocal);
    }

    [Fact]
    public async Task ConfirmDiscardLocalCommand_NachBestaetigung_Verwirft()
    {
        AwaitChoice(3);
        _viewModel.DiscardLocalCommand.Execute(null);

        await _viewModel.ConfirmDiscardLocalCommand.ExecuteAsync(null);

        Assert.Equal(1, _sync.DiscardedLocal);
        Assert.False(_viewModel.IsConfirmingDiscardLocal);
    }
}
