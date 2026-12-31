using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Tests.Sync;

internal sealed class FakeSyncApi : ISyncApi
{
    private static readonly PullResponse _empty = new([], 0, false, false);

    public List<PushRequest> Pushes { get; } = [];

    public List<long> Pulls { get; } = [];

    public Func<PushRequest, ApiResult<PushResponse>> OnPush { get; set; } = request => Accept(request);

    public Func<long, ApiResult<PullResponse>> OnPull { get; set; } = _ => new ApiResult<PullResponse>(_empty, ApiFailure.None);

    public static ApiResult<PushResponse> Accept(PushRequest request) => new(
        new PushResponse(request.Changes.Select(change => new ChangeResult(change.ChangeId, SyncKinds.Accepted, null)).ToList()),
        ApiFailure.None);

    public Task<ApiResult<PushResponse>> PushAsync(Uri server, string token, PushRequest request, CancellationToken cancellationToken)
    {
        Pushes.Add(request);
        return Task.FromResult(OnPush(request));
    }

    public Task<ApiResult<PullResponse>> PullAsync(Uri server, string token, long cursor, CancellationToken cancellationToken)
    {
        Pulls.Add(cursor);
        return Task.FromResult(OnPull(cursor));
    }
}

internal sealed class FakeSyncCredentials : ISyncCredentials
{
    public bool Expired { get; private set; }

    /// <summary>Falsch: kein Konto oder abgelaufene Anmeldung.</summary>
    public bool Available { get; set; } = true;

    /// <summary>Konto-Schluessel; ein Wechsel zwischen zwei Aufrufen simuliert ein anderes Konto.</summary>
    public string Key { get; set; } = "server|anna";

    /// <summary>Nach so vielen Aufrufen von <see cref="GetAsync"/> wechselt das Konto zu <see cref="NextKey"/>.</summary>
    public int SwitchAfterGets
    {
        get;
        set
        {
            field = value;
            _gets = 0;
        }
    } = -1;

    public string NextKey { get; set; } = "server|ben";

    private int _gets;

    /// <summary>Wird bei jedem Aufruf von <see cref="GetAsync"/> vor dem Lesen ausgefuehrt (Konto wechselt waehrend des Lesens).</summary>
    public Action? OnGet { get; set; }

    /// <summary>Wird nach dem Sperren ausgefuehrt (anderes Konto meldet sich an).</summary>
    public Action? OnExpired { get; set; }

    public string Token { get; private set; } = "token";

    public void SignInAs(string key, string token = "token")
    {
        Key = key;
        Token = token;
        Expired = false;
    }

    public Task<SyncCredentials?> GetAsync(CancellationToken cancellationToken)
    {
        OnGet?.Invoke();
        var result = Available && !Expired ? new SyncCredentials(new Uri("https://huskety.example.org"), Token, Key) : null;
        if (++_gets == SwitchAfterGets)
        {
            Key = NextKey;
        }

        return Task.FromResult<SyncCredentials?>(result);
    }

    public Task<bool> IsCurrentAsync(SyncCredentials used, CancellationToken cancellationToken) =>
        Task.FromResult(used.Key == Key && (Expired || used.Token == Token));

    public Task<bool> ExpireAsync(SyncCredentials used, CancellationToken cancellationToken)
    {
        if (used.Key != Key || used.Token != Token)
        {
            return Task.FromResult(false);
        }

        Expired = true;
        OnExpired?.Invoke();
        return Task.FromResult(true);
    }
}

internal sealed class FakeDeviceId(Guid id) : IDeviceIdProvider
{
    public Guid DeviceId { get; } = id;
}

internal sealed class FakeAccount : IAccountService
{
    public AccountState State { get; private set; } = AccountState.SignedIn;

    public string? ServerAddress => "https://huskety.example.org";

    public string? UserName => "anna";

    public bool IsFileFallback => false;

    public event EventHandler? StateChanged;

    public void Change(AccountState state)
    {
        State = state;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<SignInResult> SignInAsync(SignInRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task SignOutAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<AccountActionResult> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<AccountActionResult> EndDeviceAsync(DeviceDto device, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<AccessTokenList> ListAccessTokensAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<NewAccessToken> CreateAccessTokenAsync(string name, bool canWrite, DateTimeOffset? expiresAt, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<AccountActionResult> RevokeAccessTokenAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
}
