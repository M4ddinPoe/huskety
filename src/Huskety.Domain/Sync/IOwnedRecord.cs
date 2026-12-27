namespace Huskety.Domain.Sync;

/// <summary>Ein Eintrag, der genau einem Konto gehoert.</summary>
public interface IOwnedRecord
{
    Guid Id { get; }

    Guid OwnerId { get; }

    /// <summary>Im Papierkorb ab dem Zeitpunkt der Markierung.</summary>
    Versioned<bool> Deleted { get; }
}
