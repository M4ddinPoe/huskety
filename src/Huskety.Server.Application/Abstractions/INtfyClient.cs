using Huskety.Server.Application.Ntfy;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Sendet Nachrichten an einen ntfy-Server, immer ueber den HttpClient fuer ausgehende Aufrufe.</summary>
public interface INtfyClient
{
    Task<NtfySendResult> SendAsync(NtfyMessage message, CancellationToken cancellationToken);
}
