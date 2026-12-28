using System.Diagnostics;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Reminders;

/// <summary>
/// Versucht zuerst die Systemmeldung (<paramref name="system"/>). Scheitert sie, etwa ohne Session-D-Bus oder ohne
/// Benachrichtigungsdienst, kommt die Erinnerung ueber <paramref name="fallback"/> ins Fenster. Das wird einmal geloggt, nur mit
/// dem Fehlertyp, nie mit Inhalten der Aufgabe. Jede Erinnerung versucht die Systemmeldung erneut, damit ein spaeter gestarteter
/// Dienst genutzt wird.
/// </summary>
internal sealed class FallbackReminderNotifier(IReminderNotifier system, IReminderNotifier fallback) : IReminderNotifier
{
    private int _logged;

    public async Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken)
    {
        try
        {
            await system.NotifyAsync(notice, cancellationToken);
            return;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (Interlocked.Exchange(ref _logged, 1) == 0)
            {
                Trace.TraceWarning("Systemmeldung nicht verfuegbar, Erinnerungen erscheinen im Fenster: {0}", exception.GetType().Name);
            }
        }

        await fallback.NotifyAsync(notice, cancellationToken);
    }
}
