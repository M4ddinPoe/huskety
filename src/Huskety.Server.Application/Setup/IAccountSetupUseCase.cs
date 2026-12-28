namespace Huskety.Server.Application.Setup;

/// <summary>Ersteinrichtung: legt das Admin-Konto an, geschuetzt durch den Einrichtungscode.</summary>
public interface IAccountSetupUseCase
{
    Task<bool> IsAdminRequiredAsync(CancellationToken cancellationToken);

    Task<SetupResult> CompleteAsync(SetupInput input, CancellationToken cancellationToken);
}
