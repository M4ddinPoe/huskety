namespace Huskety.App.Infrastructure.Account;

/// <summary>Verschluesselt Daten fuer den aktuellen Nutzer des Betriebssystems (unter Windows DPAPI).</summary>
internal interface IBlobProtector
{
    byte[] Protect(byte[] data);

    byte[] Unprotect(byte[] data);
}
