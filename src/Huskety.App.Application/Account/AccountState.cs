namespace Huskety.App.Application.Account;

/// <summary>Zustand der Anmeldung dieses Geraets.</summary>
public enum AccountState
{
    /// <summary>Kein Konto: die App arbeitet nur lokal. Das ist ein gueltiger Zustand.</summary>
    LocalOnly,

    SignedIn,

    /// <summary>Der Server hat das Token abgelehnt. Die App arbeitet offline weiter und bittet um neue Anmeldung.</summary>
    SessionExpired,
}
