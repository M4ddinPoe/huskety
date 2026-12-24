using Huskety.Server.Application.Auth;
using Huskety.Server.Application.Setup;
using Huskety.Server.Application.Startup;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Application;

public static class ServerApplicationExtensions
{
    public static IServiceCollection AddServerApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISetupCodeGate, SetupCodeGate>();
        services.AddSingleton<ILoginThrottle, LoginThrottle>();
        services.AddScoped<IAccountSetupUseCase, AccountSetupUseCase>();
        services.AddScoped<ILoginUseCase, LoginUseCase>();
        services.AddScoped<IServerBootstrap, ServerBootstrap>();
        return services;
    }
}
