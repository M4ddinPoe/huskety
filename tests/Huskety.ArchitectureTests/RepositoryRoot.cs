namespace Huskety.ArchitectureTests;

/// <summary>Findet das Wurzelverzeichnis des Repos (dort liegt Huskety.sln), ausgehend vom Testausgabeordner.</summary>
internal static class RepositoryRoot
{
    private const string _solutionFile = "Huskety.sln";

    public static string Path { get; } = Find();

    public static string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    private static string Find()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, _solutionFile)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException($"{_solutionFile} wurde oberhalb von {AppContext.BaseDirectory} nicht gefunden.");
    }
}
