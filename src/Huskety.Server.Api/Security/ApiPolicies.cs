namespace Huskety.Server.Api.Security;

/// <summary>Namen der Autorisierungsrichtlinien.</summary>
internal static class ApiPolicies
{
    /// <summary>Gueltige Sitzung, auch bei ausstehendem Passwortwechsel. Nur fuer den Passwortwechsel selbst.</summary>
    public const string Session = "HusketySession";

    /// <summary>Gueltige Sitzung mit abgeschlossenem Passwortwechsel. Standard fuer alle weiteren Endpunkte.</summary>
    public const string User = "HusketyUser";

    /// <summary>Angemeldeter, nicht gesperrter Admin der Verwaltungsseite.</summary>
    public const string Admin = "HusketyAdmin";
}
