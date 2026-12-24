namespace Huskety.Server.Application.Startup;

/// <summary>Der Server kann nicht starten. Die Meldung ist fuer den Admin gedacht und enthaelt keine Geheimnisse.</summary>
public sealed class StartupException : Exception
{
    public StartupException()
    {
    }

    public StartupException(string message)
        : base(message)
    {
    }

    public StartupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
