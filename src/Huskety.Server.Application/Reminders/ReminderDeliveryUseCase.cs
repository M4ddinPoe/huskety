using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Ntfy;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Reminders;

/// <summary>
/// Genau einmal je Erinnerung: Die Zustellung entsteht ueber einen eindeutigen Schluessel, eine Instanz uebernimmt sie mit
/// Sperre und schreibt danach das Ergebnis. Nachricht mit Titel "Huskety" und dem Aufgabentitel als Text, ohne Link und Notiz.
/// </summary>
internal sealed class ReminderDeliveryUseCase(
    IReminderDeliveryStore store, NtfyDispatch dispatch, HusketySettings settings, TimeProvider time) : IReminderDeliveryUseCase
{
    public const string MessageTitle = "Huskety";

    private const int _batchSize = 50;

    public async Task RunAsync(string hiddenTitleText, CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        await store.PruneAsync(now - ReminderSchedule.Retention, cancellationToken);
        await AddDueAsync(now, cancellationToken);
        IReadOnlyList<ClaimedReminder> claimed;
        do
        {
            claimed = await store.ClaimAsync(now, ReminderSchedule.RetryDelays, _batchSize, cancellationToken);
            // Gleichzeitig senden: So bleibt ein Stapel unter einem Zeitlimit und damit innerhalb der Sperre.
            var outcomes = await Task.WhenAll(claimed.Select(reminder => DeliverAsync(reminder, now, hiddenTitleText, cancellationToken)));
            // Auch beim Herunterfahren: Was gesendet wurde, muss als gesendet gelten, sonst kaeme es nach dem Neustart erneut.
            await store.FinishAsync(outcomes, now, CancellationToken.None);
        }
        while (claimed.Count == _batchSize && !cancellationToken.IsCancellationRequested);
    }

    private async Task AddDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (earliest, latest) = ReminderSchedule.LocalWindow(now);
        var candidates = await store.FindCandidatesAsync(earliest, latest, settings.NtfyDefaultUrl is not null, cancellationToken);
        var due = candidates
            .Where(candidate => ReminderSchedule.IsDue(DueAt(candidate.Key.ReminderAt, candidate.TimeZone), now))
            .Select(candidate => candidate.Key)
            .ToList();
        if (due.Count > 0)
        {
            await store.AddAsync(due, now, cancellationToken);
        }
    }

    private async Task<ReminderOutcome> DeliverAsync(
        ClaimedReminder reminder, DateTimeOffset now, string hiddenTitleText, CancellationToken cancellationToken)
    {
        if (!Applies(reminder, now) || reminder.Ntfy is not { } ntfy || dispatch.EffectiveUrl(ntfy.ServerUrl) is not { } url)
        {
            return new(reminder.Key, reminder.OwnerId, ReminderResult.Released);
        }

        var body = ntfy.HideTitle || string.IsNullOrWhiteSpace(reminder.Title) ? hiddenTitleText : reminder.Title;
        var message = new NtfyMessage(url, ntfy.Topic, null, MessageTitle, body);
        var result = await SendSafelyAsync(ntfy.ProtectedToken, message, cancellationToken);
        if (result == NtfySendResult.Sent)
        {
            return new(reminder.Key, reminder.OwnerId, ReminderResult.Sent);
        }

        return reminder.Attempts < ReminderSchedule.RetryDelays.Count
            ? new(reminder.Key, reminder.OwnerId, ReminderResult.Retry)
            : new(reminder.Key, reminder.OwnerId, ReminderResult.Failed, NtfyDispatch.ErrorOf(result));
    }

    // Ein Fehler darf den Stapel nicht abbrechen: Sonst gingen die Ergebnisse der anderen verloren und sie kaemen doppelt.
    // Beim Herunterfahren zaehlt der Versuch als fehlgeschlagen, der naechste folgt nach der Wartezeit.
    private async Task<NtfySendResult> SendSafelyAsync(string? protectedToken, NtfyMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await dispatch.SendAsync(protectedToken, message, cancellationToken);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return NtfySendResult.Unreachable;
        }
    }

    // Seit dem Anlegen kann die Aufgabe erledigt, die Erinnerung geaendert oder die Zeitzone gewechselt worden sein.
    private bool Applies(ClaimedReminder reminder, DateTimeOffset now) =>
        reminder.Open
        && reminder.CurrentReminderAt == reminder.Key.ReminderAt
        && ReminderSchedule.IsDue(DueAt(reminder.Key.ReminderAt, reminder.TimeZone), now);

    private DateTimeOffset DueAt(DateTime local, string? timeZone) =>
        ReminderSchedule.DueAt(local, TimeZones.Effective(timeZone, settings.DefaultTimeZone));
}
