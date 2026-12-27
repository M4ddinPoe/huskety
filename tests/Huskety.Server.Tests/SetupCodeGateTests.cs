using System.Text.RegularExpressions;
using Huskety.Server.Application;
using Huskety.Server.Application.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class SetupCodeGateTests
{
    private static ISetupCodeGate CreateGate() =>
        new ServiceCollection().AddServerApplication().BuildServiceProvider().GetRequiredService<ISetupCodeGate>();

    [Fact]
    public void Issue_Aufruf_LiefertZwoelfZeichenInDreiGruppen()
    {
        var code = CreateGate().Issue();

        Assert.Matches(new Regex("^[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{4}(-[ABCDEFGHJKMNPQRSTUVWXYZ23456789]{4}){2}$"), code);
    }

    [Fact]
    public void Redeem_CodeOhneBindestricheInKleinbuchstaben_WirdAkzeptiert()
    {
        var gate = CreateGate();
        var code = gate.Issue().Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

        Assert.Equal(SetupCodeCheck.Accepted, gate.Redeem(code));
    }

    [Fact]
    public void Redeem_ZweitesMalMitRichtigemCode_GiltNurEinmal()
    {
        var gate = CreateGate();
        var code = gate.Issue();
        gate.Redeem(code);

        Assert.NotEqual(SetupCodeCheck.Accepted, gate.Redeem(code));
    }

    [Fact]
    public void Redeem_NachFuenfFehlversuchen_SperrtAuchDenRichtigenCode()
    {
        var gate = CreateGate();
        var code = gate.Issue();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(SetupCodeCheck.Wrong, gate.Redeem("AAAA-AAAA-AAAA"));
        }

        Assert.Equal(SetupCodeCheck.Locked, gate.Redeem(code));
    }

    [Fact]
    public void Issue_NachSperre_ErzeugtNeuenGueltigenCode()
    {
        var gate = CreateGate();
        gate.Issue();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            gate.Redeem("AAAA-AAAA-AAAA");
        }

        var fresh = gate.Issue();

        Assert.Equal(SetupCodeCheck.Accepted, gate.Redeem(fresh));
    }

    [Fact]
    public void Redeem_OhneAusgegebenenCode_IstGesperrt()
    {
        Assert.Equal(SetupCodeCheck.Locked, CreateGate().Redeem("AAAA-AAAA-AAAA"));
    }
}
