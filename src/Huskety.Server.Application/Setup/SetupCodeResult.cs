namespace Huskety.Server.Application.Setup;

/// <summary>Ergebnis einer Pruefung des Einrichtungscodes.</summary>
/// <param name="RetryAfter">Restliche Sperrdauer der Quelladresse, nur bei <see cref="SetupCodeCheck.Locked"/>.</param>
/// <param name="NewLock">Dauer der Sperre, die dieser Fehlversuch ausgeloest hat, sonst null.</param>
public sealed record SetupCodeResult(SetupCodeCheck Check, TimeSpan? RetryAfter = null, TimeSpan? NewLock = null);
