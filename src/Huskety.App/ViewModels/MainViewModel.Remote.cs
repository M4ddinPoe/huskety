namespace Huskety.App.ViewModels;

/// <summary>Live-Aktualisierung (US-408): Aenderungen anderer Geraete erscheinen ohne eigenes Zutun.</summary>
public sealed partial class MainViewModel
{
    private bool _remoteRefreshing;
    private bool _remoteRefreshAgain;

    private void AttachRemoteChanges()
    {
        if (Sync is { } sync)
        {
            sync.RemoteChangesApplied += () => _ = ShowRemoteChangesAsync();
        }

        if (Settings?.Import is { } import)
        {
            // Lokaler Import (US-702c): neue Eintraege erscheinen sofort, wie nach einem Abgleich.
            import.DataImported += () => _ = ShowRemoteChangesAsync();
        }
    }

    /// <summary>
    /// Laedt Listen, die offene Liste, "Heute" und (ueber <c>Lists.Reloaded</c>) den Papierkorb neu. Meldungen waehrend
    /// des Ladens fuehren zu genau einem weiteren Durchlauf. Laeuft auf dem UI-Thread.
    /// </summary>
    public async Task ShowRemoteChangesAsync()
    {
        if (_remoteRefreshing)
        {
            _remoteRefreshAgain = true;
            return;
        }

        _remoteRefreshing = true;
        try
        {
            do
            {
                _remoteRefreshAgain = false;
                await RefreshViewsAsync();
            }
            while (_remoteRefreshAgain);
        }
        finally
        {
            _remoteRefreshing = false;
        }
    }

    private async Task RefreshViewsAsync()
    {
        try
        {
            // Offene Listeneinstellungen wuerden beim Neuaufbau verworfen: Die Listen laden dann erst beim naechsten Mal.
            if (!IsSettingsOpen)
            {
                await Lists.RefreshAsync();
            }

            await Tasks.RefreshAsync();
            if (Today is { } today)
            {
                await today.RequestReloadAsync();
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank: Die Ansichten bleiben, wie sie sind; die naechste Meldung versucht es erneut.
        }
    }
}
