namespace Huskety.Server.Tests;

/// <summary>Uhr fuer Tests, die immer denselben Zeitpunkt liefert (24.12.2026, 12:00 UTC).</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private static readonly DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;
}
