using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// US-410: Abmelden loescht die Daten des Kontos vom Geraet. Sind noch Aenderungen nicht beim Server, fragt der Bereich
/// vorher nach, weil sie sonst verloren gehen.
/// </summary>
public sealed partial class AccountViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnsentText))]
    private int _unsentCount;

    [ObservableProperty]
    private bool _isConfirmingSignOut;

    public string UnsentText => UnsentCount == 1
        ? Strings.AccountSignOutUnsentOne
        : Strings.Format(nameof(Strings.AccountSignOutUnsentMany), UnsentCount);

    /// <summary>Ohne ausstehende Aenderungen meldet es sofort ab, sonst zeigt es die Warnung.</summary>
    [RelayCommand]
    private Task SignOutAsync() => RunBusyAsync(async token =>
    {
        var unsent = await _signOut.CountUnsentAsync(token);
        if (unsent > 0)
        {
            UnsentCount = unsent;
            IsConfirmingSignOut = true;
            return;
        }

        await SignOutNowAsync(token);
    });

    [RelayCommand]
    private Task ConfirmSignOutAsync() => RunBusyAsync(SignOutNowAsync);

    [RelayCommand]
    private void CancelSignOut() => IsConfirmingSignOut = false;

    /// <summary>
    /// Scheitert nach dem Loeschen nur das Entfernen des Tokens, ist das Konto trotzdem lokal vergessen: Geraete und Tokens
    /// verschwinden dann ebenfalls, die Fehlermeldung zeigt <see cref="GuardAsync"/>.
    /// </summary>
    private async Task SignOutNowAsync(CancellationToken token)
    {
        IsConfirmingSignOut = false;
        Message = string.Empty;
        try
        {
            await _signOut.SignOutAsync(token);
        }
        finally
        {
            if (_account.State != AccountState.SignedIn)
            {
                Devices.Clear();
                Tokens.Clear();
                Ntfy?.Clear();
                Ai?.Clear();
            }
        }
    }

    /// <summary>Waehrend einer Aktion sind die Knoepfe gesperrt; ein zweiter Klick startet nichts Neues.</summary>
    private async Task RunBusyAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await GuardAsync(action);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
