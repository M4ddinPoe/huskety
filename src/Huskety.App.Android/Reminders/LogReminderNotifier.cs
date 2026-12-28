using System.Globalization;
using Android.Util;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Android.Reminders;

/// <summary>Vorlaeufig (US-501b): schreibt nur ins Log, ohne Titel. Meldungen und Kanaele folgen mit US-501c.</summary>
internal sealed class LogReminderNotifier : IReminderNotifier
{
    public Task NotifyAsync(PlannedReminderDto reminder, CancellationToken cancellationToken)
    {
        Log.Info(
            ReceiverWork.LogTag,
            string.Create(CultureInfo.InvariantCulture, $"Erinnerung faellig: Aufgabe {reminder.TaskId:D}, Zeitpunkt {reminder.At:O}"));
        return Task.CompletedTask;
    }
}
