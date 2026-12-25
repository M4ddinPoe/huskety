namespace Huskety.App.Infrastructure.Account;

/// <summary>Der System-Speicher fuer Geheimnisse ist nicht erreichbar oder hat den Zugriff abgelehnt.</summary>
internal sealed class SecretStoreException : Exception
{
    public SecretStoreException(string message)
        : base(message)
    {
    }

    public SecretStoreException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
