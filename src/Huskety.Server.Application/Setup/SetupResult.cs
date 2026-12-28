namespace Huskety.Server.Application.Setup;

/// <summary>Ergebnis der Ersteinrichtung.</summary>
/// <param name="RetryAfter">Restliche Sperrdauer der Quelladresse, nur bei <see cref="SetupOutcome.CodeLocked"/>.</param>
/// <param name="NewLock">Dauer der Sperre, die diese Anfrage ausgeloest hat, sonst null.</param>
public sealed record SetupResult(SetupOutcome Outcome, TimeSpan? RetryAfter = null, TimeSpan? NewLock = null);
