using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Sync;

/// <summary>Bringt der Kopf kein eigenes <see cref="IBackgroundSyncLog"/> mit, wird der Hintergrundabgleich nicht protokolliert.</summary>
internal sealed class SilentBackgroundSyncLog : IBackgroundSyncLog
{
    public void Info(string message)
    {
        // Ohne Protokoll des Kopfes: nichts.
    }

    public void Warn(string message)
    {
        // Ohne Protokoll des Kopfes: nichts.
    }
}
