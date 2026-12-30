using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die Endpunkte des eigenen KI-Zugangs unter /api/v1/account/ai. Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface IAiApi
{
    /// <summary>Liest den eigenen Zugang und welcher Zugang gilt; der Schluessel kommt nie zurueck.</summary>
    Task<ApiResult<AccountAiResponse>> GetAiAsync(Uri server, string token, CancellationToken cancellationToken);

    Task<ApiResult<AccountAiResponse>> PutAiAsync(Uri server, string token, AccountAiRequest request, CancellationToken cancellationToken);

    Task<ApiResult<bool>> DeleteAiAsync(Uri server, string token, CancellationToken cancellationToken);

    /// <summary>Laesst den Server den geltenden Zugang beim KI-Anbieter pruefen.</summary>
    Task<ApiResult<bool>> TestAiAsync(Uri server, string token, CancellationToken cancellationToken);
}
