namespace Huskety.App.Application.Sync;

internal interface ISyncCredentials
{
    /// <summary>Die Zugangsdaten, oder <c>null</c> ohne Konto, ohne Token oder mit abgelaufener Anmeldung.</summary>
    Task<SyncCredentials?> GetAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Der Server hat das Token von <paramref name="used"/> abgelehnt: Anmeldung als abgelaufen markieren, aber nur, wenn
    /// noch genau diese Sitzung (Konto und Token) angemeldet ist. Pruefung und Sperrung laufen unteilbar gegenueber einer
    /// Anmeldung; bei einer anderen Sitzung (anderes Konto oder neue Anmeldung desselben Nutzers) passiert nichts.
    /// </summary>
    /// <returns>Wahr, wenn die Sitzung gesperrt wurde; falsch, wenn inzwischen eine andere angemeldet ist.</returns>
    Task<bool> ExpireAsync(SyncCredentials used, CancellationToken cancellationToken);

    /// <summary>
    /// Ist noch die Sitzung <paramref name="used"/> angemeldet (gleiches Konto; gleiches Token oder von ihr als abgelaufen
    /// markiert)? Anders als <see cref="GetAsync"/> erkennt das auch eine abgelaufene Anmeldung als die eigene.
    /// </summary>
    Task<bool> IsCurrentAsync(SyncCredentials used, CancellationToken cancellationToken);
}
