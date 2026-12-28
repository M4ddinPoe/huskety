using Huskety.Domain.Sync;
using Huskety.Domain.Todos;

namespace Huskety.Domain.Tests;

public sealed class StampMonotonicTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Set_ZweiAenderungenImSelbenTick_ZweiterStempelIstGroesser()
    {
        var field = new Stamped<string>("a", _now);

        var first = field.Set("b", _now);
        var second = first.Set("c", _now);

        Assert.Equal(_now + StampClock.Tick, first.UpdatedAt);
        Assert.Equal(_now + StampClock.Tick + StampClock.Tick, second.UpdatedAt);
    }

    [Fact]
    public void Set_UhrLaeuftZurueck_StempelBleibtNichtKleiner()
    {
        var field = new Stamped<string>("a", _now);

        var changed = field.Set("b", _now.AddMinutes(-10));

        Assert.True(changed.UpdatedAt > field.UpdatedAt);
    }

    [Fact]
    public void Set_UhrLiegtNachDemLetztenStempel_NimmtDieUhr()
    {
        var field = new Stamped<string>("a", _now);

        Assert.Equal(_now.AddSeconds(1), field.Set("b", _now.AddSeconds(1)).UpdatedAt);
    }

    [Fact]
    public void Set_Server_ZweiAenderungenImSelbenTick_ZweiterStempelIstGroesser()
    {
        var field = new Versioned<string>("a", _now, "s");

        var first = field.Set("b", _now, "s");
        var second = first.Set("c", _now, "s");

        Assert.True(first.ChangedAt > field.ChangedAt);
        Assert.True(second.ChangedAt > first.ChangedAt);
    }
}
