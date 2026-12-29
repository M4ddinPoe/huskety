using Android.Util;
using Huskety.App.Android.Reminders;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Android.Sync;

/// <summary>Schreibt den Ablauf des Abgleichs im Hintergrund ins Systemprotokoll (Tag "Huskety", lesbar mit <c>adb logcat</c>).</summary>
internal sealed class AndroidBackgroundSyncLog : IBackgroundSyncLog
{
    public void Info(string message) => Log.Info(ReceiverWork.LogTag, message);

    public void Warn(string message) => Log.Warn(ReceiverWork.LogTag, message);
}
