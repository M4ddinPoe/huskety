namespace Huskety.App.Application.Abstractions;

/// <summary>Der Speicher fuer Geheimnisse ist nicht erreichbar, hat den Zugriff abgelehnt oder ist beschaedigt.</summary>
public sealed class SecretStoreException : Exception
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
