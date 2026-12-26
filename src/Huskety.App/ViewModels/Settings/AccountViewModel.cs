using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Bereich "Konto" in den Einstellungen: Anmelden, Abmelden, Passwort aendern, Geraete.</summary>
public sealed partial class AccountViewModel : ObservableObject, IDisposable
{
    private readonly IAccountService _account;
    private readonly CancellationTokenSource _cancellation = new();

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
        Tokens = new AccessTokensViewModel(account);
        ServerAddress = account.ServerAddress ?? string.Empty;
        UserName = account.UserName ?? string.Empty;
        _state = account.State;
        account.StateChanged += (_, _) => State = account.State;
        _ = InitializeAsync();
    }

    /// <summary>Bricht laufende Anfragen ab (App-Ende); sie melden dann keinen Fehler.</summary>
    public void Dispose()
    {
        _cancellation.Cancel();
        Tokens.Dispose();
    }

    /// <summary>Der Bereich "Zugriffstokens", sichtbar nur bei angemeldetem Konto.</summary>
    public AccessTokensViewModel Tokens { get; }

    /// <summary>Liest den Token-Speicher abseits der Oberflaeche und laedt danach die Geraete.</summary>
    private async Task InitializeAsync()
    {
        await GuardAsync(async token =>
        {
            await _account.InitializeAsync(token);
            State = _account.State;
            if (State == AccountState.SignedIn)
            {
                await LoadDevicesAsync(token);
                await Tokens.LoadAsync(token);
            }
        });
    }

    /// <summary>
    /// Fuehrt eine Aktion aus und meldet Fehler des Speichers oder der Dateien als Nachricht statt als Absturz.
    /// Ein Abbruch ist kein Fehler und bleibt still.
    /// </summary>
    private async Task GuardAsync(Func<CancellationToken, Task> action)
    {
        try
        {
            await action(_cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Die App wird beendet oder die Anfrage wurde abgebrochen: nichts anzeigen.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecretStoreException or CryptographicException)
        {
            Message = Strings.AccountErrorFailed;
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
    private Task SignOutAsync() => GuardAsync(async token =>
    {
        await _account.SignOutAsync(token);
        Devices.Clear();
        Tokens.Clear();
        Message = string.Empty;
    });

    private async Task RunSignInAsync(bool confirmed)
    {
        IsBusy = true;
        try
        {
            await GuardAsync(async token =>
            {
                var request = new SignInRequest(ServerAddress, UserName, Password, DeviceName, confirmed);
                var result = await _account.SignInAsync(request, token);
                await ApplyAsync(result, token);
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApplyAsync(SignInResult result, CancellationToken token)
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
            await LoadDevicesAsync(token);
            await Tokens.LoadAsync(token);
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
