using Huskety.Server.Application.Scan;

namespace Huskety.Server.Tests.Scan;

public sealed class ScanThrottleTests
{
    private readonly AdvancingTimeProvider _clock = new();

    private ScanThrottle Throttle => new(_clock);

    [Fact]
    public void TryEnter_20ScansInEinerStunde_SindErlaubt()
    {
        var throttle = Throttle;
        var user = Guid.NewGuid();

        var results = Enumerable.Range(0, ScanThrottle.MaxScans).Select(_ => throttle.TryEnter(user)).ToList();

        Assert.All(results, Assert.Null);
    }

    [Fact]
    public void TryEnter_21ScanInEinerStunde_LiefertWartezeitBisDerAeltesteAblaeuft()
    {
        var throttle = Throttle;
        var user = Guid.NewGuid();
        throttle.TryEnter(user);
        _clock.Advance(TimeSpan.FromMinutes(10));
        for (var i = 1; i < ScanThrottle.MaxScans; i++)
        {
            throttle.TryEnter(user);
        }

        var retryAfter = throttle.TryEnter(user);

        Assert.Equal(TimeSpan.FromMinutes(50), retryAfter);
    }

    [Fact]
    public void TryEnter_NachAblaufDerStunde_IstWiederFrei()
    {
        var throttle = Throttle;
        var user = Guid.NewGuid();
        for (var i = 0; i < ScanThrottle.MaxScans; i++)
        {
            throttle.TryEnter(user);
        }

        _clock.Advance(TimeSpan.FromHours(1));

        Assert.Null(throttle.TryEnter(user));
    }

    [Fact]
    public void TryEnter_AbgelehnterScan_ZaehltNicht()
    {
        var throttle = Throttle;
        var user = Guid.NewGuid();
        for (var i = 0; i < ScanThrottle.MaxScans + 5; i++)
        {
            throttle.TryEnter(user);
        }

        _clock.Advance(TimeSpan.FromHours(1));
        var results = Enumerable.Range(0, ScanThrottle.MaxScans).Select(_ => throttle.TryEnter(user)).ToList();

        Assert.All(results, Assert.Null);
    }

    [Fact]
    public void TryEnter_AnderesKonto_HatEigeneGrenze()
    {
        var throttle = Throttle;
        var anna = Guid.NewGuid();
        for (var i = 0; i < ScanThrottle.MaxScans; i++)
        {
            throttle.TryEnter(anna);
        }

        Assert.NotNull(throttle.TryEnter(anna));
        Assert.Null(throttle.TryEnter(Guid.NewGuid()));
    }

    [Fact]
    public async Task TryEnter_ParalleleScans_UeberschreitenDieGrenzeNicht()
    {
        var throttle = Throttle;
        var user = Guid.NewGuid();

        var results = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => throttle.TryEnter(user))));

        Assert.Equal(ScanThrottle.MaxScans, results.Count(result => result is null));
    }
}
