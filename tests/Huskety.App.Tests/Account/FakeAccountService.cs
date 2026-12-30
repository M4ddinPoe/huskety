using Huskety.App.Application.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Account;

internal sealed class FakeAccountService : IAccountService
{
    public AccountState State { get; set; }

    public string? ServerAddress => "https://huskety.example.org";

    public string? UserName => "anna";

    public bool IsFileFallback => false;

    public SignInResult SignInResult { get; set; } = SignInResult.Success;

    public AccountActionResult DevicesResult { get; set; } = AccountActionResult.Success;

    public Exception? SignInException { get; set; }

    public List<bool> Confirmations { get; } = [];

    public event EventHandler? StateChanged
    {
        add { }
        remove { }
    }

    public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<SignInResult> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        Confirmations.Add(request.ConfirmedInsecure);
        return SignInException is null ? Task.FromResult(SignInResult) : Task.FromException<SignInResult>(SignInException);
    }

    public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public AccountActionResult PasswordResult { get; set; } = AccountActionResult.Success;

    public Task<AccountActionResult> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken) =>
        Task.FromResult(PasswordResult);

    public Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new DeviceList(DevicesResult, []));

    public Task<AccountActionResult> EndDeviceAsync(DeviceDto device, CancellationToken cancellationToken) =>
        Task.FromResult(AccountActionResult.Success);

    public List<AccessTokenDto> AccessTokens { get; } = [];

    public AccountActionResult TokenResult { get; set; } = AccountActionResult.Success;

    public (string Name, bool CanWrite, DateTimeOffset? ExpiresAt)? LastCreated { get; private set; }

    public Task<AccessTokenList> ListAccessTokensAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new AccessTokenList(TokenResult, AccessTokens.ToList()));

    public Task<NewAccessToken> CreateAccessTokenAsync(
        string name, bool canWrite, DateTimeOffset? expiresAt, CancellationToken cancellationToken)
    {
        LastCreated = (name, canWrite, expiresAt);
        if (TokenResult == AccountActionResult.Success)
        {
            AccessTokens.Add(new AccessTokenDto(Guid.NewGuid(), name, canWrite, DateTimeOffset.UtcNow, null, expiresAt));
        }

        return Task.FromResult(new NewAccessToken(TokenResult, TokenResult == AccountActionResult.Success ? "hky_geheim" : null));
    }

    public Task<AccountActionResult> RevokeAccessTokenAsync(Guid id, CancellationToken cancellationToken)
    {
        AccessTokens.RemoveAll(item => item.Id == id);
        return Task.FromResult(TokenResult);
    }
}
