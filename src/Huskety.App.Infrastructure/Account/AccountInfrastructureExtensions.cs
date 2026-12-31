using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Sync;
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
        services.AddSingleton(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(30))));
        services.AddSingleton<IAccountApi>(provider => provider.GetRequiredService<HttpAccountApi>());
        services.AddSingleton<ISyncApi>(provider => provider.GetRequiredService<HttpAccountApi>());
        services.AddSingleton<INoteVersionApi>(provider => provider.GetRequiredService<HttpAccountApi>());

        // Die Testnachricht wartet auf den Aufruf des Servers bei ntfy (dort bis 60 Sekunden): eigenes, laengeres Zeitlimit.
        services.AddSingleton<INtfyApi>(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(90))));

        // Ebenso der Verbindungstest des KI-Zugangs (US-602b), der Server wartet dort auf den Anbieter.
        services.AddSingleton<IAiApi>(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(90))));

        // Der Scan (US-603c) laedt bis 5 MB hoch und wartet dann auf den KI-Anbieter (dort bis 60 Sekunden).
        services.AddSingleton<IScanApi>(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(120))));

        // Der Export (US-701b) enthaelt alle Daten des Kontos und kann bei vielen Aufgaben dauern.
        services.AddSingleton<IExportApi>(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(120))));

        // Der Import (US-702b) laedt bis 20 MB hoch, der Server legt alles in einer Transaktion an.
        services.AddSingleton<IImportApi>(_ => new HttpAccountApi(CreateClient(TimeSpan.FromSeconds(180))));

        // Der Ereignisstrom bleibt offen: ohne Gesamtzeitlimit, Stille erkennt HttpSyncEvents selbst.
        services.AddSingleton<ISyncEvents>(provider =>
            new HttpSyncEvents(CreateClient(Timeout.InfiniteTimeSpan), provider.GetRequiredService<TimeProvider>()));
        return services;
    }

    /// <summary>
    /// Keine Weiterleitungen: das Token geht nur an die Adresse, die der Nutzer bestaetigt hat. Bei HTTP verbindet
    /// <see cref="PrivateAddressConnector"/> nur zu den geprueften privaten Adressen.
    /// </summary>
    private static HttpClient CreateClient(TimeSpan timeout) =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectCallback = PrivateAddressConnector.ConnectAsync })
        {
            Timeout = timeout,
        };
}
