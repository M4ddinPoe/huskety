using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService(
    IAccountApi api,
    IAccountSettings settings,
    ISecretStore secrets,
    IHostResolver resolver,
    IAppVersionProvider version) : IAccountService, IDisposable
{
    private const string _tokenKey = "session-token";

    private volatile bool _hasToken;

    /// <summary>Haelt Anmelden und Sperren des Tokens auseinander: Schluesselpruefung und Entfernen laufen unteilbar.</summary>
    private readonly SemaphoreSlim _tokenGate = new(1, 1);

    public event EventHandler? StateChanged;

    public void Dispose() => _tokenGate.Dispose();

    public string? ServerAddress => settings.ServerAddress;

    public string? UserName => settings.UserName;

    public bool IsFileFallback => secrets.IsFileFallback;

    /// <summary>
    /// Kommt aus dem Speicher im Arbeitsspeicher: <see cref="InitializeAsync"/> liest den Token-Speicher einmal,
    /// danach halten Anmelden, Ablauf und Abmelden den Wert aktuell. Der Zugriff blockiert so nie die Oberflaeche.
    /// </summary>
    public AccountState State
    {
        get
        {
            if (settings.SessionExpired)
            {
                return AccountState.SessionExpired;
            }

            // Ein Token ohne Serveradresse (etwa nach einer unlesbaren account.json) ist unbrauchbar: lokaler Modus.
            return _hasToken && !string.IsNullOrEmpty(settings.ServerAddress) ? AccountState.SignedIn : AccountState.LocalOnly;
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        // Unter der Sperre: eine gleichzeitige Anmeldung wird weder ueberschrieben noch ihr Token als verwaist entfernt.
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            var token = await LoadTokenAsync(cancellationToken);
            if (token is not null && string.IsNullOrEmpty(settings.ServerAddress))
            {
                await TryRemoveOrphanAsync(cancellationToken);
                token = null;
            }

            _hasToken = token is not null;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    public async Task<SignInResult> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var check = await ServerAddressRules.CheckAsync(request.ServerAddress, resolver, cancellationToken);
        var rejected = check.Status switch
        {
            AddressStatus.Invalid => SignInResult.InvalidAddress,
            AddressStatus.Rejected => SignInResult.InsecureAddress,
            AddressStatus.NeedsConfirmation when !request.ConfirmedInsecure => SignInResult.NeedsConfirmation,
            _ => (SignInResult?)null,
        };
        if (rejected is { } result)
        {
            return result;
        }

        var server = check.Address!;
        var info = await api.GetInfoAsync(server, cancellationToken);
        if (!info.IsSuccess)
        {
            return info.Failure == ApiFailure.Network ? SignInResult.ServerUnreachable : SignInResult.Failed;
        }

        return AppVersionRules.IsSupported(version.Current, info.Value!.MinAppVersion)
            ? await LoginAsync(server, request, cancellationToken)
            : SignInResult.AppTooOld;
    }

    private async Task<SignInResult> LoginAsync(Uri server, SignInRequest request, CancellationToken cancellationToken)
    {
        var body = new LoginRequest(request.UserName.Trim(), request.Password, request.DeviceName.Trim());
        var login = await api.LoginAsync(server, body, cancellationToken);
        if (!login.IsSuccess)
        {
            return login.Failure switch
            {
                ApiFailure.InvalidCredentials => SignInResult.InvalidCredentials,
                ApiFailure.Locked => SignInResult.Locked,
                ApiFailure.Network => SignInResult.ServerUnreachable,
                _ => SignInResult.Failed,
            };
        }

        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            await PersistAsync(server, body.UserName, login.Value!.Token, cancellationToken);
            _hasToken = true;

            // Noch unter der Sperre: wer danach Zugangsdaten liest, hat die Meldung schon bekommen und erkennt den Wechsel.
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _tokenGate.Release();
        }

        return login.Value.MustChangePassword ? SignInResult.PasswordChangeRequired : SignInResult.Success;
    }

    /// <summary>
    /// Erst das Konto, dann das Token: scheitert eines von beiden, wird das Konto zurueckgenommen, damit weder
    /// ein Token ohne Konto noch ein Konto ohne Token zurueckbleibt.
    /// </summary>
    private async Task PersistAsync(Uri server, string userName, string token, CancellationToken cancellationToken)
    {
        var completed = false;
        try
        {
            settings.SaveAccount(server.GetLeftPart(UriPartial.Authority), userName);
            await secrets.StoreAsync(_tokenKey, token, cancellationToken);
            settings.SetSessionExpired(false);
            completed = true;
        }
        finally
        {
            if (!completed)
            {
                await RollbackAsync();
            }
        }
    }

    private async Task RollbackAsync()
    {
        try
        {
            settings.Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Der urspruengliche Fehler ist der aussagekraeftigere.
        }

        try
        {
            await secrets.RemoveAsync(_tokenKey, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecretStoreException)
        {
            // Best effort, siehe oben.
        }
    }
}
