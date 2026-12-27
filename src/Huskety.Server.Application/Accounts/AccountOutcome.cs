namespace Huskety.Server.Application.Accounts;

/// <summary>Ausgang einer Konto-Verwaltung durch den Admin.</summary>
public enum AccountOutcome
{
    Done,
    NotFound,
    InvalidUserName,
    NameTaken,

    /// <summary>Ein Admin kann sein eigenes Konto nicht sperren, loeschen oder herabstufen.</summary>
    OwnAccount,

    /// <summary>Der letzte Admin kann weder gesperrt, geloescht noch herabgestuft werden.</summary>
    LastAdmin,

    /// <summary>Beim Loeschen wurde der Benutzername nicht richtig eingetippt.</summary>
    ConfirmationMismatch,
}
