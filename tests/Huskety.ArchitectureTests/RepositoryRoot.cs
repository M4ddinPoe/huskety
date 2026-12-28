namespace Huskety.ArchitectureTests;

/// <summary>Findet das Wurzelverzeichnis des Repos (dort liegt Huskety.sln), ausgehend vom Testausgabeordner.</summary>
internal static class RepositoryRoot
{
    private const string SolutionFile = "Huskety.sln";

    public static string Path { get; } = Find();

    public static string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    private static string Find()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException($"{SolutionFile} wurde oberhalb von {AppContext.BaseDirectory} nicht gefunden.");
    }
}
