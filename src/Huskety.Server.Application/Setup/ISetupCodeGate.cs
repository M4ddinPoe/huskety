using System.Net;

namespace Huskety.Server.Application.Setup;

/// <summary>Haelt den Einrichtungscode im Speicher. Er gilt einmal, hoechstens 30 Minuten und nur bis zum Neustart.</summary>
public interface ISetupCodeGate
{
    /// <summary>Ein Code ist ausgegeben und noch nicht verwendet (er kann trotzdem abgelaufen sein).</summary>
    bool IsOpen { get; }

    /// <summary>Erzeugt einen neuen Code als <c>XXXX-XXXX-XXXX</c>, gueltig 30 Minuten. Ein alter Code verfaellt.</summary>
    IssuedSetupCode Issue();

    /// <summary>
    /// Prueft den Code. Bei Erfolg ist er verbraucht. Nach 5 falschen Codes in 15 Minuten ist die Quelladresse
    /// (IPv6: ihr /64-Netz) 15 Minuten gesperrt. Andere Adressen sind davon nicht betroffen.
    /// </summary>
    SetupCodeResult Redeem(string code, IPAddress? source);

    /// <summary>Macht den zuletzt verbrauchten Code wieder gueltig, wenn das Konto nicht gespeichert werden konnte.</summary>
    void Restore();
}
