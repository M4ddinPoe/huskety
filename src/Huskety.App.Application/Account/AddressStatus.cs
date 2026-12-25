namespace Huskety.App.Application.Account;

/// <summary>Ergebnis der Pruefung einer Serveradresse.</summary>
public enum AddressStatus
{
    /// <summary>Keine gueltige Adresse.</summary>
    Invalid,

    /// <summary>HTTPS, ohne Rueckfrage erlaubt.</summary>
    Secure,

    /// <summary>HTTP an eine private Adresse; erlaubt nur nach ausdruecklicher Bestaetigung.</summary>
    NeedsConfirmation,

    /// <summary>HTTP an eine oeffentliche oder unbekannte Adresse; nie erlaubt.</summary>
    Rejected,
}
