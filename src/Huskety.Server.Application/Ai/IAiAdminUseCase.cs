namespace Huskety.Server.Application.Ai;

/// <summary>Verwaltung des KI-Anbieters fuer alle Konten (Seite /admin/ki).</summary>
public interface IAiAdminUseCase
{
    /// <summary>Der gespeicherte Anbieter, ohne gespeicherten Anbieter die Vorgaben.</summary>
    Task<AiAdminView> GetAsync(CancellationToken cancellationToken);

    /// <summary>Speichert. Ein leerer <paramref name="newKey"/> laesst den gespeicherten Schluessel unveraendert.</summary>
    Task<AiSaveOutcome> SaveAsync(AiAdminInput input, string? newKey, CancellationToken cancellationToken);

    Task RemoveKeyAsync(CancellationToken cancellationToken);

    /// <summary>Prueft die gespeicherten Angaben mit <c>GET {Basis-URL}/models</c>.</summary>
    Task<AiCheckResult> TestAsync(CancellationToken cancellationToken);
}
