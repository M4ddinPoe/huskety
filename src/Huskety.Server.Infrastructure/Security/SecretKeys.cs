using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Infrastructure.Security;

/// <summary>Data Protection fuer Geheimnisse (ntfy-Tokens, spaeter KI-Schluessel).</summary>
internal static class SecretKeys
{
    /// <summary>Volume mit den Schluesseln (docs/festlegungen.md, "Geheimnisse"). Muss mitgesichert werden.</summary>
    public const string Directory = "/data/keys";

    /// <summary>Fester Name, damit die Schluessel nach einem Update oder Umzug des Programms weiter passen.</summary>
    public const string ApplicationName = "huskety";

    public static IServiceCollection AddSecretProtection(this IServiceCollection services)
    {
        services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(Directory));
        return services;
    }
}
