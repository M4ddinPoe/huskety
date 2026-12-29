using Android;
using Android.Content;
using Android.Content.PM;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Fragt ab Android 13 nach POST_NOTIFICATIONS, wenn der Nutzer zum ersten Mal eine Erinnerung setzt. Gefragt wird nur einmal;
/// wer ablehnt, kann die Meldungen spaeter in den Android-Einstellungen der App erlauben. Aeltere Versionen brauchen keine Frage.
/// </summary>
internal sealed class AndroidNotificationPrompt(Context context) : INotificationPrompt
{
    private const int _requestCode = 501;
    private const string _preferencesName = "huskety.reminders";
    private const string _askedKey = "notificationPermissionAsked";

    public void RequestOnce()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33)
            || context.CheckSelfPermission(Manifest.Permission.PostNotifications) == Permission.Granted)
        {
            return;
        }

        var activity = ForegroundActivity.Current;
        var preferences = context.GetSharedPreferences(_preferencesName, FileCreationMode.Private);
        if (activity is null || preferences is null || preferences.GetBoolean(_askedKey, false))
        {
            return;
        }

        using (var editor = preferences.Edit())
        {
            editor?.PutBoolean(_askedKey, true);
            editor?.Commit();
        }

        string[] permissions = [Manifest.Permission.PostNotifications];
        activity.RunOnUiThread(() => activity.RequestPermissions(permissions, _requestCode));
    }
}
