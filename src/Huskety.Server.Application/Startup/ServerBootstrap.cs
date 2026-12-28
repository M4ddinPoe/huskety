using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Setup;

namespace Huskety.Server.Application.Startup;

internal sealed class ServerBootstrap(
    IDatabaseMigrator migrator,
    IUserRepository users,
    ISetupCodeGate gate) : IServerBootstrap
{
    public async Task<IssuedSetupCode?> RunAsync(CancellationToken cancellationToken)
    {
        await migrator.MigrateAsync(cancellationToken);
        return await users.AnyAdminAsync(cancellationToken) ? null : gate.Issue();
    }
}
