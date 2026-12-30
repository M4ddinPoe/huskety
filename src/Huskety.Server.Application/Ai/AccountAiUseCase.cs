using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ai;

internal sealed class AccountAiUseCase(
    IAiSettingsStore adminStore, IOwnAiSettingsStore ownStore, ISecretProtector protector, IAiClient client, TimeProvider time)
    : IAccountAiUseCase
{
    public async Task<AccountAiResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var own = await ownStore.FindAsync(userId, cancellationToken);
        var selected = await AiProviderSelection.SelectAsync(adminStore, ownStore, userId, cancellationToken);
        return new AccountAiResponse(own?.BaseUrl, own?.Model, own?.ProtectedKey is not null, selected.Source);
    }

    public async Task<AccountAiPutResult> PutAsync(Guid userId, AccountAiRequest request, CancellationToken cancellationToken)
    {
        if (!AiProviderSelection.OwnAllowed(await adminStore.FindAsync(cancellationToken)))
        {
            return AccountAiPutResult.Disabled;
        }

        var input = AccountAiRules.Normalize(request);
        var errors = AccountAiRules.Validate(input.BaseUrl, input.Model, input.ApiKey);
        if (errors.Any)
        {
            return AccountAiPutResult.From(errors.ToResult<AccountAiResponse>());
        }

        var now = time.GetUtcNow();
        var entry = await ownStore.FindAsync(userId, cancellationToken) ?? OwnAiSettings.Create(userId, input.BaseUrl!, input.Model!, now);
        entry.Change(input.BaseUrl!, input.Model!, now);
        if (input.ApiKey is { } key)
        {
            entry.ChangeKey(key.Length == 0 ? null : protector.Protect(key));
        }

        await ownStore.UpsertAsync(entry, keepKey: input.ApiKey is null, cancellationToken);
        return AccountAiPutResult.From(TodoResults.Ok(await GetAsync(userId, cancellationToken)));
    }

    public async Task<TodoOutcome> DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        await ownStore.DeleteAsync(userId, cancellationToken) ? TodoOutcome.Ok : TodoOutcome.NotFound;

    public async Task<AiCheckResult?> TestAsync(Guid userId, CancellationToken cancellationToken)
    {
        var selected = await AiProviderSelection.SelectAsync(adminStore, ownStore, userId, cancellationToken);
        if (selected.Source == AiSources.None)
        {
            return null;
        }

        var baseUrl = new Uri(selected.BaseUrl, UriKind.Absolute);
        if (selected.ProtectedKey is null)
        {
            return await client.ListModelsAsync(baseUrl, null, cancellationToken);
        }

        return protector.Unprotect(selected.ProtectedKey) is { } key
            ? await client.ListModelsAsync(baseUrl, key, cancellationToken)
            : AiCheckResult.KeyUnreadable;
    }
}
