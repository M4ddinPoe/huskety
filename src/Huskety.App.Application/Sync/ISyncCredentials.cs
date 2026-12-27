namespace Huskety.App.Application.Sync;

internal interface ISyncCredentials
{
    /// <summary>Die Zugangsdaten, oder <c>null</c> ohne Konto, ohne Token oder mit abgelaufener Anmeldung.</summary>
    Task<SyncCredentials?> GetAsync(CancellationToken cancellationToken);

    /// <summary>Der Server hat das Token abgelehnt: Anmeldung als abgelaufen markieren.</summary>
    Task ExpireAsync(CancellationToken cancellationToken);
}
