namespace Huskety.Server.Application.Outbound;

/// <summary>
/// Ein ausgehender Aufruf zielte nach der Namensaufloesung auf eine gesperrte Adresse (Loopback, privates Netz,
/// Link-Local, Metadatendienst). Aufrufer uebersetzen sie in den Problem-Type <c>outbound-blocked</c>.
/// Die Meldung nennt bewusst weder Adresse noch Namen, damit sie gefahrlos geloggt werden kann.
/// </summary>
public sealed class OutboundBlockedException : Exception
{
    private const string _defaultMessage = "Das Ziel des ausgehenden Aufrufs ist gesperrt.";

    public OutboundBlockedException()
        : base(_defaultMessage)
    {
    }

    public OutboundBlockedException(string message)
        : base(message)
    {
    }

    public OutboundBlockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
