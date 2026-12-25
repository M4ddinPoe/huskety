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

    public event EventHandler? StateChanged;

    public string? ServerAddress => settings.ServerAddress;

    public string? UserName => settings.UserName;

    public bool IsFileFallback => secrets.IsFileFallback;

    public AccountState State
    {
        get
        {
            if (settings.SessionExpired)
            {
                return AccountState.SessionExpired;
            }

            return secrets.Load(_tokenKey) is null ? AccountState.LocalOnly : AccountState.SignedIn;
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

        secrets.Store(_tokenKey, login.Value!.Token);
        settings.SaveAccount(server.GetLeftPart(UriPartial.Authority), body.UserName);
        settings.SetSessionExpired(false);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return login.Value.MustChangePassword ? SignInResult.PasswordChangeRequired : SignInResult.Success;
    }
}
