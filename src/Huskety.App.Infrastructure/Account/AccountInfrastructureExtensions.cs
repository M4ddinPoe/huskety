using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.App.Infrastructure.Account;

internal static class AccountInfrastructureExtensions
{
    /// <summary>Registriert Konto-Speicher und API-Client. Ein Kopf darf vorher einen eigenen <see cref="ISecretStore"/> setzen.</summary>
    public static IServiceCollection AddAccountInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<ISecretStore>(provider =>
            SecretStoreFactory.Create(provider.GetRequiredService<IDatabasePathProvider>()));
        services.AddSingleton<IAccountSettings, FileAccountSettings>();
        services.AddSingleton<IHostResolver, DnsHostResolver>();
        services.AddSingleton<IAppVersionProvider, AssemblyAppVersion>();
        services.AddSingleton(_ => new HttpAccountApi(CreateClient()));
        services.AddSingleton<IAccountApi>(provider => provider.GetRequiredService<HttpAccountApi>());
        services.AddSingleton<ISyncApi>(provider => provider.GetRequiredService<HttpAccountApi>());
        services.AddSingleton<INoteVersionApi>(provider => provider.GetRequiredService<HttpAccountApi>());
        return services;
    }

    /// <summary>
    /// Keine Weiterleitungen: das Token geht nur an die Adresse, die der Nutzer bestaetigt hat. Bei HTTP verbindet
    /// <see cref="PrivateAddressConnector"/> nur zu den geprueften privaten Adressen.
    /// </summary>
    private static HttpClient CreateClient() =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectCallback = PrivateAddressConnector.ConnectAsync })
        {
            Timeout = TimeSpan.FromSeconds(30),
        };
}
