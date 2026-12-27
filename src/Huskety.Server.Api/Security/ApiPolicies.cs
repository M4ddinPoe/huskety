namespace Huskety.Server.Api.Security;

/// <summary>Namen der Autorisierungsrichtlinien.</summary>
internal static class ApiPolicies
{
    /// <summary>
    /// Gueltige Sitzung (kein Zugriffstoken), auch bei ausstehendem Passwortwechsel.
    /// Nur fuer Passwortwechsel und Abmelden.
    /// </summary>
    public const string Session = "HusketySession";

    /// <summary>Gueltige Sitzung oder Zugriffstoken mit abgeschlossenem Passwortwechsel. Standard fuer alle weiteren Endpunkte.</summary>
    public const string User = "HusketyUser";

    /// <summary>Wie <see cref="User"/>, aber nur mit Sitzung: Token-Verwaltung und Sitzungsliste.</summary>
    public const string Interactive = "HusketyInteractive";

    /// <summary>Recht zum Schreiben. Sitzungen duerfen immer, Zugriffstokens nur mit "Lesen und Schreiben".</summary>
    public const string Write = "HusketyWrite";

    /// <summary>Angemeldeter, nicht gesperrter Admin der Verwaltungsseite.</summary>
    public const string Admin = "HusketyAdmin";
}
