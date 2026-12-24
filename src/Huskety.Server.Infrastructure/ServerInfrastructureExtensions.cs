using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Infrastructure.Persistence;
using Huskety.Server.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Infrastructure;

public static class ServerInfrastructureExtensions
{
    /// <summary>Registriert PostgreSQL und die Ports. <see cref="HusketySettings"/> muss registriert sein.</summary>
    public static IServiceCollection AddServerInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<HusketyDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<HusketySettings>().ConnectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IDatabaseMigrator, PostgresMigrator>();
        services.AddSingleton<IPasswordService, PasswordService>();
        return services;
    }
}
