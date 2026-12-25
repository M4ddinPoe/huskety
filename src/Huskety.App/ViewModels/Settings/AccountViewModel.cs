using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Bereich "Konto" in den Einstellungen: Anmelden, Abmelden, Passwort aendern, Geraete.</summary>
public sealed partial class AccountViewModel : ObservableObject
{
    private readonly IAccountService _account;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSignedIn), nameof(IsSignedOut), nameof(IsExpired), nameof(ShowFileFallback), nameof(SignedInText))]
    private AccountState _state;

    [ObservableProperty]
    private string _serverAddress = string.Empty;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _deviceName = Environment.MachineName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    private string _message = string.Empty;

    [ObservableProperty]
    private bool _needsConfirmation;

    [ObservableProperty]
    private bool _isBusy;

    public AccountViewModel(IAccountService account)
    {
        _account = account;
        ServerAddress = account.ServerAddress ?? string.Empty;
        UserName = account.UserName ?? string.Empty;
        _state = account.State;
        account.StateChanged += (_, _) => State = account.State;
        if (_state == AccountState.SignedIn)
        {
            _ = LoadDevicesAsync();
        }
    }

    public bool IsSignedIn => State == AccountState.SignedIn;

    /// <summary>Das Formular ist sichtbar, solange nicht angemeldet ist (auch bei abgelaufener Anmeldung).</summary>
    public bool IsSignedOut => State != AccountState.SignedIn;

    /// <summary>Das Token ist abgelaufen: die App zeigt den Hinweis "Bitte erneut anmelden".</summary>
    public bool IsExpired => State == AccountState.SessionExpired;

    public bool HasMessage => Message.Length > 0;

    public bool ShowFileFallback => IsSignedIn && _account.IsFileFallback;

    public string SignedInText => Strings.Format(nameof(Strings.AccountSignedInAs), _account.UserName ?? string.Empty, _account.ServerAddress ?? string.Empty);

    [RelayCommand]
    private Task SignInAsync() => RunSignInAsync(confirmed: false);

    [RelayCommand]
    private Task ConfirmInsecureAsync() => RunSignInAsync(confirmed: true);

    [RelayCommand]
    private void CancelConfirmation() => NeedsConfirmation = false;

    [RelayCommand]
    private async Task SignOutAsync()
    {
        await _account.SignOutAsync(CancellationToken.None);
        Devices.Clear();
        Message = string.Empty;
    }

    private async Task RunSignInAsync(bool confirmed)
    {
        IsBusy = true;
        try
        {
            var request = new SignInRequest(ServerAddress, UserName, Password, DeviceName, confirmed);
            var result = await _account.SignInAsync(request, CancellationToken.None);
            await ApplyAsync(result);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Message = Strings.AccountErrorFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApplyAsync(SignInResult result)
    {
        NeedsConfirmation = result == SignInResult.NeedsConfirmation;
        Message = MessageFor(result);
        if (result is SignInResult.Success or SignInResult.PasswordChangeRequired)
        {
            CurrentPassword = result == SignInResult.PasswordChangeRequired ? Password : string.Empty;
            Password = string.Empty;
        }

        if (result == SignInResult.Success)
        {
            await LoadDevicesAsync();
        }
    }

    private static string MessageFor(SignInResult result) => result switch
    {
        SignInResult.InvalidAddress => Strings.AccountErrorAddress,
        SignInResult.InsecureAddress => Strings.AccountErrorInsecure,
        SignInResult.NeedsConfirmation => Strings.AccountConfirmHttp,
        SignInResult.ServerUnreachable => Strings.AccountErrorUnreachable,
        SignInResult.AppTooOld => Strings.AccountErrorAppTooOld,
        SignInResult.InvalidCredentials => Strings.AccountErrorCredentials,
        SignInResult.Locked => Strings.AccountErrorLocked,
        SignInResult.PasswordChangeRequired => Strings.AccountPasswordChangeRequired,
        SignInResult.Success => string.Empty,
        _ => Strings.AccountErrorFailed,
    };
}
