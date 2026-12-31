using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.App.Infrastructure.Export;
using Huskety.App.Infrastructure.Import;
using Huskety.App.Infrastructure.Persistence;
using Huskety.App.Infrastructure.Recognition;
using Huskety.App.Infrastructure.Scan;
using Huskety.App.Infrastructure.Sync;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.App.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registriert die lokale SQLite-Datenhaltung. Ohne eigenen <see cref="IDatabasePathProvider"/>
    /// des Kopfes liegt die Datenbank im App-Datenordner.
    /// </summary>
    public static IServiceCollection AddAppInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IDatabasePathProvider, AppDataPathProvider>();
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<IDatabaseMigrator>(provider =>
            new SqliteDatabaseMigrator(provider.GetRequiredService<SqliteConnectionFactory>(), SchemaScripts.All));
        services.AddSingleton<ISqliteConnectionFactory>(provider =>
            new MigratingConnectionFactory(
                provider.GetRequiredService<SqliteConnectionFactory>(),
                provider.GetRequiredService<IDatabaseMigrator>()));
        services.AddSingleton<ITodoListRepository, SqliteTodoListRepository>();
        services.AddSingleton<IFolderRepository, SqliteFolderRepository>();
        services.AddSingleton<ITaskRepository, SqliteTaskRepository>();
        services.AddSingleton<IStepRepository, SqliteStepRepository>();
        services.AddSingleton<IListMemberRepository, SqliteListMemberRepository>();
        services.AddSingleton<ISyncStore, SqliteSyncStore>();
        services.AddSingleton<INoteVersionCounts, SqliteNoteVersionCounts>();
        services.AddSingleton<IShownReminderStore, SqliteShownReminderStore>();
        services.AddSingleton<IDeviceIdProvider, FileDeviceId>();
        services.AddSingleton<ILanguageSettings, FileLanguageSettings>();
        services.AddSingleton<IThemeSettings, FileThemeSettings>();
        services.AddAccountInfrastructure();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IDateRecognizer, DateRecognizer>();
        services.AddSingleton<IScanImagePreparer>(_ => new ScanImagePreparer());
        services.AddSingleton<ILocalExportSource, LocalExportSource>();
        services.AddSingleton<ILocalImportStore, LocalImportStore>();
        return services;
    }
}
