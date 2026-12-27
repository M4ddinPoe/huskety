using System.Reflection;

namespace Huskety.Server.Application;

/// <summary>Version und API-Kompatibilitaet des Servers, ausgeliefert ueber GET /api/v1/info.</summary>
public static class ServerInfo
{
    /// <summary>
    /// Kleinste unterstuetzte App-Version. Haengt an der API-Kompatibilitaet und wird nur in
    /// Pull Requests geaendert, die die API inkompatibel aendern.
    /// </summary>
    public const string MinAppVersion = "0.1.0";

    public const int ApiVersion = 1;

    public static string ServerVersion { get; } = ReadVersion();

    private static string ReadVersion()
    {
        var text = typeof(ServerInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
        var end = text.IndexOfAny(['-', '+']);
        return end < 0 ? text : text[..end];
    }
}
