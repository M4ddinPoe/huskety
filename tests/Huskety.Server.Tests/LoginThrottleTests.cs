using Huskety.Server.Application.Auth;

namespace Huskety.Server.Tests;

public sealed class LoginThrottleTests
{
    private const string _account = "ADMIN";

    private readonly SkippingTimeProvider _time = new();
    private readonly LoginThrottle _throttle;

    public LoginThrottleTests() => _throttle = new LoginThrottle(_time);

    private void FailFiveTimes()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Null(_throttle.TryEnter(_account));
        }
    }

    [Fact]
    public void TryEnter_NachFuenfFehlversuchen_SperrtFuenfzehnMinuten()
    {
        FailFiveTimes();

        Assert.Equal(TimeSpan.FromMinutes(15), _throttle.TryEnter(_account));
        _time.Advance(TimeSpan.FromMinutes(15));
        Assert.Null(_throttle.TryEnter(_account));
    }

    [Fact]
    public void TryEnter_WiederholteSperren_WartezeitWaechstBisEineStunde()
    {
        foreach (var minutes in new[] { 15, 30, 60, 60 })
        {
            FailFiveTimes();
            Assert.Equal(TimeSpan.FromMinutes(minutes), _throttle.TryEnter(_account));
            _time.Advance(TimeSpan.FromMinutes(minutes));
        }
    }

    [Fact]
    public void TryEnter_EinTagNachDerSperre_BeginntWiederMitKurzerWartezeit()
    {
        FailFiveTimes();
        _time.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromHours(24));

        FailFiveTimes();

        Assert.Equal(TimeSpan.FromMinutes(15), _throttle.TryEnter(_account));
    }

    [Fact]
    public void TryEnter_FehlversucheMitGrossemAbstand_SperrtNicht()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Assert.Null(_throttle.TryEnter(_account));
            _time.Advance(TimeSpan.FromMinutes(4));
        }
    }

    [Fact]
    public void TryEnter_AnderesKonto_IstNichtBetroffen()
    {
        FailFiveTimes();

        Assert.Null(_throttle.TryEnter("ANDERE"));
    }

    [Fact]
    public void Reset_NachErfolgreicherAnmeldung_ZaehltVonVorn()
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            _throttle.TryEnter(_account);
        }

        _throttle.Reset(_account);

        FailFiveTimes();
    }
}
