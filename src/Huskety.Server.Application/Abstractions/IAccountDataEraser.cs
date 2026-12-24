namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Entfernt endgueltig alle Daten eines Kontos samt dem Konto selbst. Laeuft innerhalb von
/// <see cref="IAccountTransaction"/>. Spaetere Stories (Aufgaben, Tokens) melden ihre Daten hier an.
/// </summary>
public interface IAccountDataEraser
{
    Task EraseAsync(Guid userId, CancellationToken cancellationToken);
}
