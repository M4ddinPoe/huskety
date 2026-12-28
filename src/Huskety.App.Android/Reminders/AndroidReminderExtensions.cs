using Android.Content;
using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Reminders;

internal static class AndroidReminderExtensions
{
    /// <summary>Alarme ueber den AlarmManager, Meldungen im Kanal "Erinnerungen" und die Frage nach der Erlaubnis dafuer.</summary>
    public static IServiceCollection AddAndroidReminders(this IServiceCollection services, Context context)
    {
        services.AddSingleton<IAlarmScheduler>(new AndroidAlarmScheduler(context));
        services.AddSingleton<IReminderNotifier>(new AndroidReminderNotifier(context));
        services.AddSingleton<INotificationPermission>(new AndroidNotificationPermission(context));
        return services;
    }
}
