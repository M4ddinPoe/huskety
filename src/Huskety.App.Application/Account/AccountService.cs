using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService(
    IAccountApi api,
    IAccountSettings settings,
    ISecretStore secrets,
    IHostResolver resolver,
    IAppVersionProvider version) : IAccountService
{
    private const string _tokenKey = "session-token";

    private volatile bool _hasToken;

    public event EventHandler? StateChanged;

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

            return _hasToken ? AccountState.SignedIn : AccountState.LocalOnly;
        }
    }

    public async Task InitializeAsync()
    {
        _hasToken = await LoadTokenAsync() is not null;
        StateChanged?.Invoke(this, EventArgs.Empty);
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

        await secrets.StoreAsync(_tokenKey, login.Value!.Token);
        _hasToken = true;
        settings.SaveAccount(server.GetLeftPart(UriPartial.Authority), body.UserName);
        settings.SetSessionExpired(false);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return login.Value.MustChangePassword ? SignInResult.PasswordChangeRequired : SignInResult.Success;
    }
}
