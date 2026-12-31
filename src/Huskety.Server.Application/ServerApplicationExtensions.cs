using Huskety.Server.Application.Accounts;
using Huskety.Server.Application.Ai;
using Huskety.Server.Application.Auth;
using Huskety.Server.Application.Export;
using Huskety.Server.Application.Import;
using Huskety.Server.Application.Ntfy;
using Huskety.Server.Application.Reminders;
using Huskety.Server.Application.Scan;
using Huskety.Server.Application.Setup;
using Huskety.Server.Application.Startup;
using Huskety.Server.Application.Status;
using Huskety.Server.Application.Sync;
using Huskety.Server.Application.Todos;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Application;

public static class ServerApplicationExtensions
{
    public static IServiceCollection AddServerApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISetupCodeGate, SetupCodeGate>();
        services.AddSingleton<ILoginThrottle, LoginThrottle>();
        services.AddScoped<CredentialVerifier>();
        services.AddScoped<IAccountSetupUseCase, AccountSetupUseCase>();
        services.AddScoped<ILoginUseCase, LoginUseCase>();
        services.AddScoped<IAuthenticationUseCase, AuthenticationUseCase>();
        services.AddScoped<IPasswordChangeUseCase, PasswordChangeUseCase>();
        services.AddScoped<ISessionManagementUseCase, SessionManagementUseCase>();
        services.AddScoped<IAccessTokenUseCase, AccessTokenUseCase>();
        services.AddScoped<IAccountAdminUseCase, AccountAdminUseCase>();
        services.AddScoped<IServerBootstrap, ServerBootstrap>();
        services.AddScoped<IFolderUseCase, FolderUseCase>();
        services.AddScoped<IListUseCase, ListUseCase>();
        services.AddScoped<ITaskUseCase, TaskUseCase>();
        services.AddScoped<INoteVersionUseCase, NoteVersionUseCase>();
        services.AddScoped<IAccountUseCase, AccountUseCase>();
        services.AddScoped<NtfyDispatch>();
        services.AddScoped<INtfySettingsUseCase, NtfySettingsUseCase>();
        services.AddScoped<IReminderDeliveryUseCase, ReminderDeliveryUseCase>();
        services.AddScoped<IAiAdminUseCase, AiAdminUseCase>();
        services.AddScoped<IAiProviderResolver, AiProviderResolver>();
        services.AddScoped<IAccountAiUseCase, AccountAiUseCase>();
        services.AddSingleton<IScanThrottle, ScanThrottle>();
        services.AddScoped<IScanUseCase, ScanUseCase>();
        services.AddScoped<ISyncUseCase, SyncUseCase>();
        services.AddScoped<ISyncMaintenanceUseCase, SyncMaintenanceUseCase>();
        services.AddScoped<IChangeEventsUseCase, ChangeEventsUseCase>();
        services.AddScoped<IExportUseCase, ExportUseCase>();
        services.AddScoped<IImportUseCase, ImportUseCase>();
        services.AddSingleton<IMaintenanceRunLog, MaintenanceRunLog>();
        services.AddScoped<IServerStatusUseCase, ServerStatusUseCase>();
        return services;
    }
}
