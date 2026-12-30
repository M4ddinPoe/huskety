using Android.App;
using Android.Runtime;
using Avalonia.Android;
using Huskety.App.Android.Reminders;
using Huskety.App.Android.Scan;
using Huskety.App.Android.Sync;
using Huskety.App.Application;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure;
using Huskety.App.Resources;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android;

[Application]
public sealed class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    /// <summary>
    /// Die Dienste entstehen beim Start des Prozesses, noch vor Avalonia: Auch ein Alarm oder Neustart des Geraets bei
    /// geschlossener App startet den Prozess ohne Oberflaeche, und die Empfaenger brauchen sie dann.
    /// </summary>
    public override void OnCreate()
    {
        AppServices.Configure(() => new ServiceCollection()
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddReminderAlarms()
            .AddAppViewModels()
            .AddAndroidReminders(this)
            .AddAndroidBackgroundSync()
            .AddAndroidScan(this)
            .BuildServiceProvider());
        // Meldungen entstehen auch ohne Oberflaeche und sollen trotzdem in der gewaehlten Sprache erscheinen.
        LanguageCatalog.Apply(AppServices.Provider?.GetService<ILanguageSettings>()?.Language);
        // Gleicht ab und plant danach die Alarme neu, auch bei geschlossener App (US-504).
        BackgroundSyncWork.Schedule(this);
        base.OnCreate();
    }
}
