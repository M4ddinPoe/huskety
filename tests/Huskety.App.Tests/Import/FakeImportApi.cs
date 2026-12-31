using Huskety.App.Application.Abstractions;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>Gefaelschter Import-Client: liefert Zahlen oder einen Fehler und merkt sich die gesendeten Dateien.</summary>
internal sealed class FakeImportApi : IImportApi
{
    public ApiFailure Failure { get; set; } = ApiFailure.None;

    public ImportResponse Response { get; set; } = new(new ImportCount(1, 0), new ImportCount(2, 1), new ImportCount(5, 3));

    public List<byte[]> Sent { get; } = [];

    /// <summary>Haelt den Aufruf an, bis der Test ihn freigibt.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<ApiResult<ImportResponse>> ImportAsync(
        Uri server, string token, ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        Sent.Add(file.ToArray());
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return Failure == ApiFailure.None
            ? new ApiResult<ImportResponse>(Response, ApiFailure.None)
            : new ApiResult<ImportResponse>(null, Failure);
    }
}
