using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Sync;

/// <summary>
/// US-409: Die Wahl bei der ersten Anmeldung eines Kontos, was mit den lokalen Aufgaben geschieht. "Uebernehmen" wirkt sofort,
/// "Verwerfen" fragt ueber ein <c>confirmBanner</c> nach. Bis zur Wahl gleicht die App nicht ab.
/// </summary>
public sealed partial class SyncIndicatorViewModel
{
    [ObservableProperty]
    private bool _isConfirmingDiscardLocal;

    public bool HasLocalChoice => _sync.Status.LocalTasks is not null && _account.State == AccountState.SignedIn;

    public string LocalChoiceText => _sync.Status.LocalTasks == 1
        ? Strings.LocalDataOne
        : Strings.Format(nameof(Strings.LocalDataMany), _sync.Status.LocalTasks ?? 0);

    [RelayCommand]
    private Task AdoptLocalAsync()
    {
        IsConfirmingDiscardLocal = false;
        return ActAsync(() => _sync.AdoptLocalAsync(CancellationToken.None));
    }

    [RelayCommand]
    private void DiscardLocal() => IsConfirmingDiscardLocal = true;

    [RelayCommand]
    private Task ConfirmDiscardLocalAsync()
    {
        IsConfirmingDiscardLocal = false;
        return ActAsync(() => _sync.DiscardLocalAsync(CancellationToken.None));
    }

    [RelayCommand]
    private void CancelDiscardLocal() => IsConfirmingDiscardLocal = false;
}
