using Android.App;
using Android.Content;

namespace Huskety.App.Android.Scan;

/// <summary>Ergebnis der Kamera- bzw. Auswahl-App.</summary>
internal sealed record ScanIntentResult(Result ResultCode, Intent? Data);
