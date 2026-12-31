namespace Huskety.App.Application.Sync;

internal interface ISyncCredentials
{
    /// <summary>Die Zugangsdaten, oder <c>null</c> ohne Konto, ohne Token oder mit abgelaufener Anmeldung.</summary>
    Task<SyncCredentials?> GetAsync(CancellationToken cancellationToken);

    /// <summary>Der Server hat das Token abgelehnt: Anmeldung als abgelaufen markieren.</summary>
    Task ExpireAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Wie <see cref="ExpireAsync(CancellationToken)"/>, aber nur, wenn noch das Konto mit diesem Schluessel angemeldet ist.
    /// Pruefung und Sperrung laufen unteilbar gegenueber einer Anmeldung; bei einem anderen Konto passiert nichts.
    /// </summary>
    /// <returns>Wahr, wenn das Konto gesperrt wurde; falsch, wenn inzwischen ein anderes angemeldet ist.</returns>
    Task<bool> ExpireAsync(string key, CancellationToken cancellationToken);
}
