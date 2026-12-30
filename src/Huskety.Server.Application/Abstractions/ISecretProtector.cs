namespace Huskety.Server.Application.Abstractions;

/// <summary>Verschluesselt Geheimnisse wie ntfy-Tokens und KI-Schluessel vor dem Speichern (ASP.NET Data Protection).</summary>
public interface ISecretProtector
{
    string Protect(string secret);

    /// <summary><c>null</c>, wenn sich der Wert nicht mehr entschluesseln laesst, etwa weil die Schluessel fehlen.</summary>
    string? Unprotect(string protectedSecret);
}
