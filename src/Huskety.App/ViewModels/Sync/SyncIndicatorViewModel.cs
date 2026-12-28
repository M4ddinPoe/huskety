using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Sync;

/// <summary>
/// Das Symbol im Banner (<c>syncIndicator</c>): abgeglichen, ausstehend oder Fehler, dazu das Flyout mit der Zeit des letzten
/// Abgleichs und dem Fehler, die dauerhafte Liste "Nicht abgeglichen" mit "Erneut senden" und "Verwerfen" je abgelehnter
/// Aenderung und der Hinweis nach automatisch verworfenen Aenderungen. Nur mit Konto sichtbar.
/// </summary>
public sealed partial class SyncIndicatorViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan _refreshEvery = TimeSpan.FromSeconds(30);

    private readonly ISyncService _sync;
    private readonly IAccountService _account;
    private readonly TimeProvider _time;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly ITimer _timer;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string _noticeText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnsynced))]
    private IReadOnlyList<UnsyncedItemViewModel> _unsynced = [];

    private int _loadVersion;

    public SyncIndicatorViewModel(ISyncService sync, IAccountService account, TimeProvider time)
    {
        _sync = sync;
        _account = account;
        _time = time;
        sync.StatusChanged += OnSyncChanged;
        sync.Discarded += OnDiscarded;
        sync.RemoteChangesApplied += OnRemoteChanges;
        account.StateChanged += OnChanged;
        _timer = time.CreateTimer(_ => Post(Refresh), null, _refreshEvery, _refreshEvery);
    }

    public bool IsVisible => _account.State != AccountState.LocalOnly;

    public bool IsSynced => EffectiveState == SyncState.Synced;

    public bool IsPending => EffectiveState == SyncState.Pending;

    public bool IsError => EffectiveState == SyncState.Error;

    public bool IsSyncing => _sync.Status.IsSyncing;

    public bool CanSyncNow => !IsSyncing && _account.State == AccountState.SignedIn;

    public string StateText => SyncTexts.State(EffectiveState, IsSyncing);

    public string LastSyncText => SyncTexts.LastSync(_sync.Status.LastSyncAt, _time);

    public string ErrorText => SyncTexts.Error(EffectiveError);

    public bool HasError => EffectiveError != SyncErrorKind.None;

    public bool HasNotice => NoticeText.Length > 0;

    public bool HasUnsynced => Unsynced.Count > 0;

    private SyncState EffectiveState =>
        _account.State == AccountState.SessionExpired ? SyncState.Error : _sync.Status.State;

    private SyncErrorKind EffectiveError
    {
        get
        {
            if (_account.State == AccountState.SessionExpired)
            {
                return SyncErrorKind.SessionExpired;
            }

            return _sync.Status.State == SyncState.Error ? _sync.Status.Error : SyncErrorKind.None;
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
        _sync.StatusChanged -= OnSyncChanged;
        _sync.Discarded -= OnDiscarded;
        _sync.RemoteChangesApplied -= OnRemoteChanges;
        _account.StateChanged -= OnChanged;
    }

    /// <summary>Auf dem UI-Thread: Der Abgleich hat Aenderungen anderer Geraete uebernommen, die Ansichten laden neu (US-408).</summary>
    public event Action? RemoteChangesApplied;

    [RelayCommand(CanExecute = nameof(CanSyncNow))]
    private async Task SyncNowAsync() => await _sync.SyncNowAsync(CancellationToken.None);

    [RelayCommand]
    private void DismissNotice() => NoticeText = string.Empty;

    private void OnChanged(object? sender, EventArgs e) => Post(Refresh);

    private void OnSyncChanged(object? sender, EventArgs e)
    {
        Post(Refresh);
        if (!_sync.Status.IsSyncing)
        {
            Post(() => _ = ReloadUnsyncedAsync());
        }
    }

    private void OnDiscarded(object? sender, IReadOnlyList<SyncRejection> discarded) => Post(() => ShowNotice(discarded));

    private void OnRemoteChanges(object? sender, EventArgs e) => Post(() => RemoteChangesApplied?.Invoke());

    private void ShowNotice(IReadOnlyList<SyncRejection> discarded)
    {
        var first = discarded[0];
        var text = Strings.Format(
            nameof(Strings.SyncRejectedDetail), SyncTexts.Field(first.Kind, first.Field), SyncTexts.Reason(first.Reason));
        if (discarded.Count > 1)
        {
            text += " " + Strings.Format(nameof(Strings.SyncRejectedMore), discarded.Count - 1);
        }

        NoticeText = text;
    }

    /// <summary>Laedt die Liste neu. Eine aeltere Antwort, die nach einer neueren eintrifft, wird verworfen.</summary>
    private async Task ReloadUnsyncedAsync()
    {
        var version = ++_loadVersion;
        try
        {
            var list = await _sync.GetUnsyncedAsync(CancellationToken.None);
            if (version == _loadVersion)
            {
                Unsynced = list.Select(rejection => new UnsyncedItemViewModel(rejection, RetryAsync, DiscardAsync)).ToList();
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank: Die Liste bleibt, wie sie war; die naechste Aenderung des Stands laedt sie neu.
        }
    }

    private Task RetryAsync(SyncRejection rejection) => ActAsync(() => _sync.RetryAsync(rejection, CancellationToken.None));

    private Task DiscardAsync(SyncRejection rejection) => ActAsync(() => _sync.DiscardAsync(rejection, CancellationToken.None));

    private async Task ActAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            NoticeText = Strings.SyncActionFailed;
        }

        await ReloadUnsyncedAsync();
    }

    private void Refresh()
    {
        OnPropertyChanged(string.Empty);
        SyncNowCommand.NotifyCanExecuteChanged();
    }

    private void Post(Action action)
    {
        if (_context is null)
        {
            action();
            return;
        }

        _context.Post(_ => action(), null);
    }
}
