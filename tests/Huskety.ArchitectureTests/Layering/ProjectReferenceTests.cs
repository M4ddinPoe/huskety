using System.Xml.Linq;

namespace Huskety.ArchitectureTests.Layering;

/// <summary>Erlaubte ProjectReferences je Projekt unter src/ (Onion-Architektur aus CLAUDE.md).</summary>
public sealed class ProjectReferenceTests
{
    private const string Domain = "Huskety.Domain";
    private const string Contracts = "Huskety.Contracts";
    private const string AppApplication = "Huskety.App.Application";
    private const string AppInfrastructure = "Huskety.App.Infrastructure";
    private const string AppUi = "Huskety.App";
    private const string ServerApplication = "Huskety.Server.Application";
    private const string ServerInfrastructure = "Huskety.Server.Infrastructure";

    /// <summary>
    /// Jedes Projekt unter src/ steht hier mit den Projekten, die es referenzieren darf.
    /// Neues Projekt? Hier einer Schicht zuordnen, sonst schlaegt <see cref="AllowedReferences_JedesProjektUnterSrc_IstEingetragen"/> fehl.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> AllowedReferences = new Dictionary<string, string[]>
    {
        // Domain
        [Domain] = [],
        // Domain-nah
        [Contracts] = [],
        // Application
        [AppApplication] = [Domain, Contracts],
        [ServerApplication] = [Domain, Contracts],
        // Infrastructure
        [AppInfrastructure] = [AppApplication, Domain, Contracts],
        [ServerInfrastructure] = [ServerApplication, Domain, Contracts],
        // UI: nie direkt Domain, nie Infrastructure
        [AppUi] = [AppApplication, Contracts],
        // Koepfe und Composition Roots
        ["Huskety.App.Desktop"] = [AppUi, AppApplication, AppInfrastructure, Contracts],
        ["Huskety.App.Android"] = [AppUi, AppApplication, AppInfrastructure, Contracts],
        ["Huskety.Server.Api"] = [ServerApplication, ServerInfrastructure, Domain, Contracts],
    };

    private static Dictionary<string, string> SourceProjects() =>
        Directory.EnumerateFiles(RepositoryRoot.Combine("src"), "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), path => path, StringComparer.Ordinal);

    private static IEnumerable<string> ReferencesOf(string csprojPath) =>
        XDocument.Load(csprojPath)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')));

    [Fact]
    public void AllowedReferences_JedesProjektUnterSrc_IstEingetragen()
    {
        var missing = SourceProjects().Keys.Where(project => !AllowedReferences.ContainsKey(project));

        Assert.Empty(missing);
    }

    [Fact]
    public void AllowedReferences_JederEintrag_HatEinProjektUnterSrc()
    {
        var projects = SourceProjects();

        var stale = AllowedReferences.Keys.Where(project => !projects.ContainsKey(project));

        Assert.Empty(stale);
    }

    [Fact]
    public void ProjectReferences_AllerProjekteUnterSrc_SindErlaubt()
    {
        var violations = new List<string>();

        foreach (var (project, path) in SourceProjects())
        {
            var allowed = AllowedReferences.GetValueOrDefault(project, []);
            violations.AddRange(ReferencesOf(path)
                .Where(reference => !allowed.Contains(reference, StringComparer.Ordinal))
                .Select(reference => $"{project} -> {reference}"));
        }

        Assert.Empty(violations);
    }
}
