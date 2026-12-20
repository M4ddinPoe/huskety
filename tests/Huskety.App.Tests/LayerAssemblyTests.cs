namespace Huskety.App.Tests;

public sealed class LayerAssemblyTests
{
    [Fact]
    public void Assemblies_Geladen_HabenErwarteteNamen()
    {
        Assert.Equal("Huskety.App.Application", Application.AssemblyReference.Assembly.GetName().Name);
        Assert.Equal("Huskety.App.Infrastructure", Infrastructure.AssemblyReference.Assembly.GetName().Name);
    }
}
