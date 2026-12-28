using System.Net;
using System.Text.RegularExpressions;
using Huskety.Server.Application;
using Huskety.Server.Application.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.Server.Tests;

public sealed class SetupCodeGateTests
{
    private const string _wrongCode = "AAAA-AAAA-AAAA";

    private static readonly IPAddress _addressA = IPAddress.Parse("203.0.113.10");
    private static readonly IPAddress _addressB = IPAddress.Parse("203.0.113.11");

    private readonly AdvancingTimeProvider _time = new();
    private readonly ISetupCodeGate _gate;

    public SetupCodeGateTests()
    {
        var services = new ServiceCollection().AddServerApplication();
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_time));
        _gate = services.BuildServiceProvider().GetRequiredService<ISetupCodeGate>();
    }

    private void FailFiveTimes(IPAddress? source)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(SetupCodeCheck.Wrong, _gate.Redeem(_wrongCode, source).Check);
        }
    }

    [Fact]
    public void Issue_Aufruf_LiefertZwoelfZeichenInDreiGruppen()
    {
        var code = _gate.Issue().Code;

        Assert.Matches(new Regex("^[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{4}(-[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{4}){2}$"), code);
    }

    [Fact]
    public void Issue_Aufruf_GiltDreissigMinutenAbJetzt()
    {
        var issued = _gate.Issue();

        Assert.Equal(_time.GetUtcNow() + TimeSpan.FromMinutes(30), issued.ExpiresAt);
    }

    [Fact]
    public void Redeem_CodeOhneBindestricheInKleinbuchstaben_WirdAkzeptiert()
    {
        var code = _gate.Issue().Code.Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressA).Check);
    }

    [Fact]
    public void Redeem_ZweitesMalMitRichtigemCode_GiltNurEinmal()
    {
        var code = _gate.Issue().Code;
        _gate.Redeem(code, _addressA);

        Assert.NotEqual(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressA).Check);
    }

    [Fact]
    public void Redeem_NachFuenfFehlversuchen_SperrtAuchDenRichtigenCodeFuerFuenfzehnMinuten()
    {
        var code = _gate.Issue().Code;
        FailFiveTimes(_addressA);

        var locked = _gate.Redeem(code, _addressA);

        Assert.Equal(SetupCodeCheck.Locked, locked.Check);
        Assert.Equal(TimeSpan.FromMinutes(15), locked.RetryAfter);
    }

    [Fact]
    public void Redeem_FuenfterFehlversuch_MeldetNeueSperre()
    {
        _gate.Issue();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Assert.Null(_gate.Redeem(_wrongCode, _addressA).NewLock);
        }

        Assert.Equal(TimeSpan.FromMinutes(15), _gate.Redeem(_wrongCode, _addressA).NewLock);
    }

    [Fact]
    public void Redeem_AdresseAGesperrt_AdresseBRichtetTrotzdemEin()
    {
        var code = _gate.Issue().Code;
        FailFiveTimes(_addressA);

        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressB).Check);
    }

    [Fact]
    public void Redeem_FuenfzehnMinutenNachSperre_IstAdresseWiederFrei()
    {
        var code = _gate.Issue().Code;
        FailFiveTimes(_addressA);
        _time.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(SetupCodeCheck.Locked, _gate.Redeem(code, _addressA).Check);

        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressA).Check);
    }

    [Fact]
    public void Redeem_FehlversuchVorMehrAlsFuenfzehnMinuten_ZaehltNichtMehr()
    {
        var code = _gate.Issue().Code;
        _gate.Redeem(_wrongCode, _addressA);
        _time.Advance(TimeSpan.FromMinutes(16));
        for (var attempt = 0; attempt < 4; attempt++)
        {
            _gate.Redeem(_wrongCode, _addressA);
        }

        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressA).Check);
    }

    [Fact]
    public void Redeem_NachDreissigMinuten_LehntRichtigenCodeWieFalschenAbOhneFehlversuch()
    {
        var code = _gate.Issue().Code;
        _time.Advance(TimeSpan.FromMinutes(30));

        for (var attempt = 0; attempt < 6; attempt++)
        {
            Assert.Equal(new SetupCodeResult(SetupCodeCheck.Wrong), _gate.Redeem(code, _addressA));
        }
    }

    [Fact]
    public void Redeem_ZweiIpv6AdressenAusDemselbenNetz_TeilenSichEinenZaehler()
    {
        var code = _gate.Issue().Code;
        FailFiveTimes(IPAddress.Parse("2001:db8:1:2::1"));

        Assert.Equal(SetupCodeCheck.Locked, _gate.Redeem(code, IPAddress.Parse("2001:db8:1:2:ffff:ffff:ffff:ffff")).Check);
        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, IPAddress.Parse("2001:db8:1:3::1")).Check);
    }

    [Fact]
    public void Redeem_OhneQuelladresse_ZaehltUnterGemeinsamemSchluessel()
    {
        var code = _gate.Issue().Code;
        FailFiveTimes(null);

        Assert.Equal(SetupCodeCheck.Locked, _gate.Redeem(code, null).Check);
        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(code, _addressA).Check);
    }

    [Fact]
    public void Issue_NachSperre_ErzeugtNeuenGueltigenCode()
    {
        _gate.Issue();
        FailFiveTimes(_addressA);

        var fresh = _gate.Issue().Code;

        Assert.Equal(SetupCodeCheck.Accepted, _gate.Redeem(fresh, _addressA).Check);
    }

    [Fact]
    public void Redeem_OhneAusgegebenenCode_WirdAbgelehnt()
    {
        Assert.Equal(SetupCodeCheck.Wrong, _gate.Redeem(_wrongCode, _addressA).Check);
        Assert.False(_gate.IsOpen);
    }
}
