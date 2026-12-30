using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;

namespace Huskety.App.Tests.Ai;

/// <summary>Bildet einen unlesbaren Token-Speicher nach: jeder Aufruf wirft.</summary>
internal sealed class BrokenAiAccessService : IAiAccessService
{
    public Task<AiResult> LoadAsync(CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<AiResult> SaveAsync(AiInput input, CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<AiResult> TestAsync(AiInput input, CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<AiResult> DeleteAsync(CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");
}
