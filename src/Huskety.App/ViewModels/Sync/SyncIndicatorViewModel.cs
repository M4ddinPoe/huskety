using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Sync;

/// <summary>
/// Das Symbol im Banner (<c>syncIndicator</c>): abgeglichen, ausstehend oder Fehler, dazu das Flyout mit der Zeit des letzten
/// Abgleichs und dem Fehler, und der Hinweis nach abgelehnten Aenderungen. Nur mit Konto sichtbar.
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

    public SyncIndicatorViewModel(ISyncService sync, IAccountService account, TimeProvider time)
    {
        _sync = sync;
        _account = account;
        _time = time;
        sync.StatusChanged += OnChanged;
        sync.Rejected += OnRejected;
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
        _sync.StatusChanged -= OnChanged;
        _sync.Rejected -= OnRejected;
        _account.StateChanged -= OnChanged;
    }

    [RelayCommand(CanExecute = nameof(CanSyncNow))]
    private async Task SyncNowAsync() => await _sync.SyncNowAsync(CancellationToken.None);

    [RelayCommand]
    private void DismissNotice() => NoticeText = string.Empty;

    private void OnChanged(object? sender, EventArgs e) => Post(Refresh);

    private void OnRejected(object? sender, IReadOnlyList<SyncRejection> rejections) => Post(() => ShowNotice(rejections));

    private void ShowNotice(IReadOnlyList<SyncRejection> rejections)
    {
        var first = rejections[0];
        var text = Strings.Format(
            nameof(Strings.SyncRejectedDetail), SyncTexts.Field(first.Kind, first.Field), SyncTexts.Reason(first.Reason));
        if (rejections.Count > 1)
        {
            text += " " + Strings.Format(nameof(Strings.SyncRejectedMore), rejections.Count - 1);
        }

        NoticeText = text;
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
