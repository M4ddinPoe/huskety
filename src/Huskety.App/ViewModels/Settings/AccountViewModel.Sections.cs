namespace Huskety.App.ViewModels.Settings;

/// <summary>Bereiche, die es nur mit angemeldetem Konto gibt: Zugriffstokens, Benachrichtigungen (ntfy) und KI.</summary>
public sealed partial class AccountViewModel
{
    /// <summary>Der Bereich "KI" (US-602b), sichtbar nur bei angemeldetem Konto; null, wenn ohne ihn zusammengesetzt.</summary>
    public AiViewModel? Ai { get; }

    public bool HasAi => Ai is not null;

    /// <summary>Laedt alles, was es nur mit Konto gibt: Geraete, Zugriffstokens, die ntfy-Anbindung und den KI-Zugang.</summary>
    private async Task LoadSignedInAsync(CancellationToken token)
    {
        await LoadDevicesAsync(token);
        await Tokens.LoadAsync(token);
        if (Ntfy is not null)
        {
            await Ntfy.LoadAsync(token);
        }

        if (Ai is not null)
        {
            await Ai.LoadAsync(token);
        }
    }
}
