using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Api.Composition;

/// <summary>Laesst <see cref="IChangeListener"/> fuer die Live-Aktualisierung (US-408) im Hintergrund laufen.</summary>
internal sealed class ChangeListenerService(IChangeListener listener) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => listener.RunAsync(stoppingToken);
}
