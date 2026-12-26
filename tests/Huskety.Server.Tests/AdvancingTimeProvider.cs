namespace Huskety.Server.Tests;

/// <summary>Uhr fuer Tests, die nur durch <see cref="Advance"/> weiterlaeuft (Start: 24.12.2026, 12:00 UTC).</summary>
internal sealed class AdvancingTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;
}
