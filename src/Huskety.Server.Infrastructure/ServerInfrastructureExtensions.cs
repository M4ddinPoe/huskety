using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Startup;
using Huskety.Server.Infrastructure.Ai;
using Huskety.Server.Infrastructure.Notifications;
using Huskety.Server.Infrastructure.Ntfy;
using Huskety.Server.Infrastructure.Outbound;
using Huskety.Server.Infrastructure.Persistence;
using Huskety.Server.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Huskety.Server.Infrastructure;

public static class ServerInfrastructureExtensions
{
    /// <summary>Registriert PostgreSQL und die Ports. <see cref="HusketySettings"/> muss registriert sein.</summary>
    public static IServiceCollection AddServerInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<HusketyDbContext>((provider, options) =>
            options.UseNpgsql(Validated(provider.GetRequiredService<HusketySettings>().ConnectionString)));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IAccessTokenRepository, AccessTokenRepository>();
        services.AddScoped<IFolderStore, FolderStore>();
        services.AddScoped<IListStore, ListStore>();
        services.AddScoped<ITaskStore, TaskStore>();
        services.AddScoped<INoteVersionStore, NoteVersionStore>();
        services.AddScoped<ISyncStore, SyncStore>();
        services.AddScoped<IAccountTransaction, AccountTransaction>();
        services.AddScoped<IReadSnapshot, ReadSnapshot>();
        services.AddScoped<IAccountDataEraser, AccountDataEraser>();
        services.AddScoped<IDatabaseMigrator, PostgresMigrator>();
        services.AddScoped<IServerStatusStore, ServerStatusStore>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddScoped<IChangeCounter, ChangeCounter>();
        services.AddSingleton<ChangeFeed>();
        services.AddSingleton<IChangeFeed>(provider => provider.GetRequiredService<ChangeFeed>());
        services.AddSingleton<IChangeListener, PostgresChangeListener>();
        services.AddOutboundHttp();
        services.AddScoped<INtfySettingsStore, NtfySettingsStore>();
        services.AddSingleton<INtfyClient, NtfyClient>();
        services.AddScoped<IReminderDeliveryStore, ReminderDeliveryStore>();
        services.AddScoped<IAiSettingsStore, AiSettingsStore>();
        services.AddScoped<IOwnAiSettingsStore, OwnAiSettingsStore>();
        services.AddSingleton<IAiClient, AiClient>();
        services.AddSecretProtection();
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        return services;
    }

    // Ohne die urspruengliche Meldung: Sie kann Teile des Connection-Strings und damit des Passworts enthalten.
    private static string Validated(string connectionString)
    {
        try
        {
            return new NpgsqlConnectionStringBuilder(connectionString).ConnectionString;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            throw new StartupException("HUSKETY_DB ist kein gueltiger Npgsql-Connection-String.");
        }
    }
}
