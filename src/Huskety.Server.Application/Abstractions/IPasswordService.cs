namespace Huskety.Server.Application.Abstractions;

/// <summary>Hasht und prueft Passwoerter.</summary>
public interface IPasswordService
{
    string Hash(string password);

    /// <summary>
    /// Prueft ein Passwort. Ist <paramref name="hash"/> null (unbekanntes Konto), kostet der Aufruf trotzdem
    /// dieselbe Zeit und liefert false, damit sich Konten nicht ueber die Antwortzeit erraten lassen.
    /// </summary>
    bool Verify(string? hash, string password);
}
