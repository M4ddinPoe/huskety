namespace Huskety.Server.Application.Setup;

/// <summary>Ergebnis der Ersteinrichtung.</summary>
public enum SetupOutcome
{
    Created,
    AlreadyCompleted,
    InputInvalid,
    CodeInvalid,
    CodeLocked,
}
