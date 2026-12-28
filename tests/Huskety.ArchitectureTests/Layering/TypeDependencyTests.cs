using System.Reflection;
using NetArchTest.Rules;

namespace Huskety.ArchitectureTests.Layering;

/// <summary>Verbotene Typ-Abhaengigkeiten je Schicht (Onion-Architektur aus CLAUDE.md), geprueft mit NetArchTest.</summary>
public sealed class TypeDependencyTests
{
    private static readonly string[] _efCore = ["Microsoft.EntityFrameworkCore", "Npgsql"];
    private static readonly string[] _ui = ["Huskety.App.ViewModels", "Huskety.App.Views", "Avalonia", "CommunityToolkit.Mvvm"];
    private static readonly string[] _aspNetHosting =
        ["Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Http", "Microsoft.AspNetCore.Mvc", "Microsoft.AspNetCore.Routing"];

    private static Types TypesOf(string assemblyName) => Types.InAssembly(Assembly.Load(new AssemblyName(assemblyName)));

    private static void AssertNoDependency(ConditionList conditions)
    {
        var result = conditions.GetResult();

        Assert.True(result.IsSuccessful, "Verbotene Abhaengigkeit in: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    private static void AssertAssemblyHasNoDependency(string assemblyName, params string[][] forbidden) =>
        AssertNoDependency(TypesOf(assemblyName).ShouldNot().HaveDependencyOnAny([.. forbidden.SelectMany(group => group)]));

    [Fact]
    public void Domain_KenntKeineAnderenSchichtenKeinIoUndKeinFramework()
    {
        AssertAssemblyHasNoDependency(
            "Huskety.Domain",
            ["Huskety.Contracts", "Huskety.App", "Huskety.Server"],
            ["System.IO", "System.Net", "System.Data", "Microsoft.Data", "Microsoft.Extensions", "Microsoft.AspNetCore"],
            _efCore,
            _ui);
    }

    [Fact]
    public void Contracts_KenntNurDieBcl()
    {
        AssertAssemblyHasNoDependency(
            "Huskety.Contracts",
            ["Huskety.Domain", "Huskety.App", "Huskety.Server", "Microsoft.Extensions", "Microsoft.AspNetCore"],
            _efCore,
            _ui);
    }

    [Fact]
    public void AppApplication_KenntNurDomainUndContracts()
    {
        AssertAssemblyHasNoDependency(
            "Huskety.App.Application",
            ["Huskety.App.Infrastructure", "Huskety.Server", "Microsoft.Data.Sqlite"],
            _ui);
    }

    [Fact]
    public void ServerApplication_KenntNurDomainUndContracts()
    {
        AssertAssemblyHasNoDependency(
            "Huskety.Server.Application",
            ["Huskety.Server.Infrastructure", "Huskety.Server.Api", "Huskety.App", "Microsoft.AspNetCore"],
            _efCore);
    }

    [Fact]
    public void AppInfrastructure_KenntKeineUi()
    {
        AssertAssemblyHasNoDependency("Huskety.App.Infrastructure", ["Huskety.Server"], _ui);
    }

    [Fact]
    public void ServerInfrastructure_KenntKeineApiUndKeineEndpunkte()
    {
        AssertAssemblyHasNoDependency("Huskety.Server.Infrastructure", ["Huskety.Server.Api", "Huskety.App"], _aspNetHosting);
    }

    [Fact]
    public void AppUi_KenntWederDomainNochInfrastructure()
    {
        AssertAssemblyHasNoDependency(
            "Huskety.App",
            ["Huskety.Domain", "Huskety.App.Infrastructure", "Huskety.Server", "Microsoft.Data.Sqlite"],
            _efCore);
    }

    [Fact]
    public void ServerApi_NutztInfrastructureUndEfCoreNurInComposition()
    {
        AssertNoDependency(TypesOf("Huskety.Server.Api")
            .That().DoNotResideInNamespace("Huskety.Server.Api.Composition")
            .ShouldNot().HaveDependencyOnAny([.. _efCore, "Huskety.Server.Infrastructure", "Huskety.App"]));
    }
}
