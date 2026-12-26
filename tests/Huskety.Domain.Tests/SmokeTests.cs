using Huskety.Contracts;

namespace Huskety.Domain.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void Assembly_Geladen_HatErwartetenNamen()
    {
        var name = AssemblyReference.Assembly.GetName().Name;

        Assert.Equal("Huskety.Domain", name);
    }

    [Fact]
    public void Info_Adresse_LiegtUnterApiV1()
    {
        Assert.StartsWith(ApiRoutes.Base + "/", ApiRoutes.Info, StringComparison.Ordinal);
    }
}
