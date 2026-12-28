using Android.Content;
using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Reminders;

internal static class AndroidReminderExtensions
{
    /// <summary>Alarme ueber den AlarmManager und vorlaeufig ein Notifier, der nur ins Log schreibt.</summary>
    public static IServiceCollection AddAndroidReminders(this IServiceCollection services, Context context)
    {
        services.AddSingleton<IAlarmScheduler>(new AndroidAlarmScheduler(context));
        services.AddSingleton<IReminderNotifier, LogReminderNotifier>();
        return services;
    }
}
