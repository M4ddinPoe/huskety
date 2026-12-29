using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ntfy;

namespace Huskety.App.Tests.Ntfy;

/// <summary>Bildet einen unlesbaren Token-Speicher nach: jeder Aufruf wirft.</summary>
internal sealed class BrokenNtfyService : INtfyService
{
    public Task<NtfyResult> LoadAsync(CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<NtfyResult> SaveAsync(NtfyInput input, CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<NtfyResult> TestAsync(NtfyInput input, CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");

    public Task<NtfyStatus> DeleteAsync(CancellationToken cancellationToken) => throw new SecretStoreException("kaputt");
}
