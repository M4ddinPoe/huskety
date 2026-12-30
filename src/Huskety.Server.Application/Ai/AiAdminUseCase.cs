using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Ai;

internal sealed class AiAdminUseCase(IAiSettingsStore store, ISecretProtector protector, IAiClient client, TimeProvider time)
    : IAiAdminUseCase
{
    public async Task<AiAdminView> GetAsync(CancellationToken cancellationToken) =>
        await store.FindAsync(cancellationToken) is { } found
            ? new AiAdminView(found.BaseUrl, found.Model, found.ProtectedKey is not null, found.AllowOwnProviders)
            : new AiAdminView(AiSettings.DefaultBaseUrl, null, HasKey: false, AllowOwnProviders: true);

    public async Task<AiSaveOutcome> SaveAsync(AiAdminInput input, string? newKey, CancellationToken cancellationToken)
    {
        var baseUrl = input.BaseUrl?.Trim().TrimEnd('/');
        var model = input.Model?.Trim();
        var key = string.IsNullOrWhiteSpace(newKey) ? null : newKey.Trim();
        if (Validate(baseUrl, model, key) is { } invalid)
        {
            return invalid;
        }

        var now = time.GetUtcNow();
        var entry = await store.FindAsync(cancellationToken) ?? AiSettings.Create(baseUrl!, model!, input.AllowOwnProviders, now);
        entry.Change(baseUrl!, model!, input.AllowOwnProviders, now);
        if (key is not null)
        {
            entry.ChangeKey(protector.Protect(key));
        }

        await store.UpsertAsync(entry, keepKey: key is null, cancellationToken);
        return AiSaveOutcome.Saved;
    }

    public Task RemoveKeyAsync(CancellationToken cancellationToken) => store.RemoveKeyAsync(cancellationToken);

    public async Task<AiCheckResult> TestAsync(CancellationToken cancellationToken)
    {
        var found = await store.FindAsync(cancellationToken);
        var baseUrl = new Uri(found?.BaseUrl ?? AiSettings.DefaultBaseUrl, UriKind.Absolute);
        if (found?.ProtectedKey is not { } protectedKey)
        {
            return await client.ListModelsAsync(baseUrl, null, cancellationToken);
        }

        return protector.Unprotect(protectedKey) is { } key
            ? await client.ListModelsAsync(baseUrl, key, cancellationToken)
            : AiCheckResult.KeyUnreadable;
    }

    private static AiSaveOutcome? Validate(string? baseUrl, string? model, string? key)
    {
        if (!AiSettings.IsValidBaseUrl(baseUrl))
        {
            return AiSaveOutcome.InvalidBaseUrl;
        }

        if (!AiSettings.IsValidModel(model))
        {
            return AiSaveOutcome.InvalidModel;
        }

        return key is null || AiSettings.IsValidKey(key) ? null : AiSaveOutcome.InvalidKey;
    }
}
