using System.Net;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Tests.Account;

internal sealed class FakeSecretStore : ISecretStore
{
    public Dictionary<string, string> Values { get; } = [];

    public bool IsFileFallback => false;

    public bool FailRemove { get; set; }

    public bool FailStore { get; set; }

    public Task<string?> LoadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult(Values.GetValueOrDefault(key));

    public Task StoreAsync(string key, string value, CancellationToken cancellationToken)
    {
        if (FailStore)
        {
            throw new SecretStoreException("kein Dienst");
        }

        Values[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        if (FailRemove)
        {
            throw new SecretStoreException("kein Dienst");
        }

        Values.Remove(key);
        return Task.CompletedTask;
    }
}

internal sealed class FakeAccountSettings : IAccountSettings
{
    public string? ServerAddress { get; set; }

    public string? UserName { get; private set; }

    public bool SessionExpired { get; private set; }

    public void SaveAccount(string serverAddress, string userName)
    {
        ServerAddress = serverAddress;
        UserName = userName;
    }

    public bool FailSetSessionExpired { get; set; }

    public void SetSessionExpired(bool expired)
    {
        if (FailSetSessionExpired)
        {
            throw new IOException("Platte voll");
        }

        SessionExpired = expired;
    }

    public bool FailClear { get; set; }

    public void Clear()
    {
        if (FailClear)
        {
            throw new IOException("Platte voll");
        }

        ServerAddress = null;
        UserName = null;
        SessionExpired = false;
    }
}

internal sealed class FakeHostResolver(params string[] addresses) : IHostResolver
{
    public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<IPAddress>>(addresses.Select(IPAddress.Parse).ToList());
}

internal sealed class FakeAppVersion(string current) : IAppVersionProvider
{
    public string Current { get; } = current;
}

/// <summary>Ein Server im Speicher: Info, ein Konto, Sitzungen. Jeder Aufruf lasst sich als Fehler erzwingen.</summary>
internal sealed class FakeAccountApi : IAccountApi
{
    public string MinAppVersion { get; set; } = "0.1.0";

    public ApiFailure LoginFailure { get; set; }

    public ApiFailure NextFailure { get; set; }

    public bool MustChangePassword { get; set; }

    public List<Guid> EndedSessions { get; } = [];

    public int Logouts { get; private set; }

    public string? LastDeviceName { get; private set; }

    public Task<ApiResult<InfoResponse>> GetInfoAsync(Uri server, CancellationToken cancellationToken) =>
        Task.FromResult(new ApiResult<InfoResponse>(new InfoResponse("0.1.0", MinAppVersion, 1), ApiFailure.None));

    public Task<ApiResult<LoginResponse>> LoginAsync(Uri server, LoginRequest request, CancellationToken cancellationToken)
    {
        LastDeviceName = request.DeviceName;
        return Task.FromResult(LoginFailure == ApiFailure.None
            ? new ApiResult<LoginResponse>(new LoginResponse("token-1", DateTimeOffset.UtcNow.AddDays(90), MustChangePassword), ApiFailure.None)
            : new ApiResult<LoginResponse>(null, LoginFailure));
    }

    /// <summary>Ohne Verbindung meldet die echte Anbindung <see cref="ApiFailure.Network"/>, ein Abbruch wirft.</summary>
    public ApiFailure LogoutFailure { get; set; }

    public bool LogoutCanceled { get; set; }

    /// <summary>Laeuft mitten in einer Abmeldung oder Geraete-Abfrage, etwa um eine andere Anmeldung nachzustellen.</summary>
    public Action? OnRequest { get; set; }

    public Task<ApiResult<bool>> LogoutAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Logouts++;
        OnRequest?.Invoke();
        if (LogoutCanceled)
        {
            throw new OperationCanceledException();
        }

        return Task.FromResult(new ApiResult<bool>(LogoutFailure == ApiFailure.None, LogoutFailure));
    }

    public Task<ApiResult<bool>> ChangePasswordAsync(
        Uri server, string token, ChangePasswordRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new ApiResult<bool>(NextFailure == ApiFailure.None, NextFailure));

    public Task<ApiResult<IReadOnlyList<SessionResponse>>> ListSessionsAsync(
        Uri server, string token, CancellationToken cancellationToken)
    {
        OnRequest?.Invoke();
        IReadOnlyList<SessionResponse> list =
        [
            new SessionResponse(Guid.NewGuid(), "Laptop", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, true),
        ];
        return Task.FromResult(new ApiResult<IReadOnlyList<SessionResponse>>(NextFailure == ApiFailure.None ? list : null, NextFailure));
    }

    public Task<ApiResult<bool>> EndSessionAsync(Uri server, string token, Guid sessionId, CancellationToken cancellationToken)
    {
        EndedSessions.Add(sessionId);
        return Task.FromResult(new ApiResult<bool>(NextFailure == ApiFailure.None, NextFailure));
    }

    public List<AccessTokenResponse> AccessTokens { get; } = [];

    public List<Guid> RevokedTokens { get; } = [];

    public CreateAccessTokenRequest? LastTokenRequest { get; private set; }

    public Task<ApiResult<IReadOnlyList<AccessTokenResponse>>> ListAccessTokensAsync(
        Uri server, string token, CancellationToken cancellationToken) =>
        Task.FromResult(new ApiResult<IReadOnlyList<AccessTokenResponse>>(
            NextFailure == ApiFailure.None ? AccessTokens.ToList() : null, NextFailure));

    public Task<ApiResult<CreatedAccessTokenResponse>> CreateAccessTokenAsync(
        Uri server, string token, CreateAccessTokenRequest request, CancellationToken cancellationToken)
    {
        LastTokenRequest = request;
        var details = new AccessTokenResponse(
            Guid.NewGuid(), request.Name!, request.Access!, DateTimeOffset.UtcNow, null, request.ExpiresAt);
        AccessTokens.Add(details);
        return Task.FromResult(new ApiResult<CreatedAccessTokenResponse>(
            NextFailure == ApiFailure.None ? new CreatedAccessTokenResponse("hky_" + new string('a', 32), details) : null, NextFailure));
    }

    public Task<ApiResult<bool>> RevokeAccessTokenAsync(Uri server, string token, Guid id, CancellationToken cancellationToken)
    {
        RevokedTokens.Add(id);
        AccessTokens.RemoveAll(item => item.Id == id);
        return Task.FromResult(new ApiResult<bool>(NextFailure == ApiFailure.None, NextFailure));
    }
}
