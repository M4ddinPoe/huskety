using Android.App;
using Android.Content;
using Android.Provider;
using AndroidX.Core.Content;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Android.Scan;

/// <summary>
/// Android (US-603c): Foto ueber die Kamera-App des Systems (<c>ACTION_IMAGE_CAPTURE</c>, darum ohne <c>CAMERA</c>-Berechtigung)
/// oder Bild ueber den Photo Picker (ab Android 13, davor die Auswahl des Systems). Das Kamerafoto liegt nur im Cache der
/// App und wird mit dem <see cref="ScanPhoto"/> entfernt; gewaehlte Bilder gehoeren dem Nutzer und bleiben unberuehrt.
/// </summary>
internal sealed class AndroidScanPhotoSource(Context context) : IScanPhotoSource
{
    public bool CanTakePhoto => true;

    public async Task<ScanPhoto?> TakePhotoAsync(CancellationToken cancellationToken)
    {
        var path = ScanCache.NewPhotoPath(context);
        ScanIntentResult result;
        try
        {
            result = await ScanIntents.StartAsync(CaptureIntent(path));
        }
        catch (Java.Lang.Exception exception)
        {
            // Etwa ein FileProvider, der nicht zum Manifest passt: Fuer den Nutzer gibt es dann keine Kamera.
            ScanCache.Delete(path);
            throw new ScanPhotoUnavailableException(exception);
        }
        catch
        {
            ScanCache.Delete(path);
            throw;
        }

        if (result.ResultCode != Result.Ok || !File.Exists(path))
        {
            ScanCache.Delete(path);
            return null;
        }

        // Ohne Token fuer Task.Run: Auch bei einem Abbruch muss ReadFileAsync laufen, damit die Datei entfernt wird.
        return await Task.Run(() => ReadFileAsync(path, cancellationToken), CancellationToken.None);
    }

    public async Task<ScanPhoto?> PickImageAsync(CancellationToken cancellationToken)
    {
        var result = await ScanIntents.StartAsync(PickIntent());
        if (result.ResultCode != Result.Ok || result.Data?.Data is not { } uri)
        {
            return null;
        }

        return await Task.Run(() => ReadUriAsync(uri, cancellationToken), cancellationToken);
    }

    private Intent CaptureIntent(string path)
    {
        var intent = new Intent(MediaStore.ActionImageCapture);
        intent.PutExtra(MediaStore.ExtraOutput, FileProvider.GetUriForFile(context, ScanCache.Authority(context), new Java.IO.File(path)));
        intent.AddFlags(ActivityFlags.GrantWriteUriPermission | ActivityFlags.GrantReadUriPermission);
        return intent;
    }

    private static Intent PickIntent()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return new Intent(MediaStore.ActionPickImages);
        }

        var intent = new Intent(Intent.ActionGetContent);
        intent.SetType("image/*");
        intent.AddCategory(Intent.CategoryOpenable);
        return intent;
    }

    private static async Task<ScanPhoto> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        void Release() => ScanCache.Delete(path);
        try
        {
            await using var stream = File.OpenRead(path);
            return await ScanPhoto.ReadAsync(stream, Release, cancellationToken);
        }
        catch (IOException exception)
        {
            Release();
            throw new ScanImageException(ScanImageError.Unreadable, exception);
        }
    }

    private async Task<ScanPhoto> ReadUriAsync(global::Android.Net.Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = context.ContentResolver?.OpenInputStream(uri)
                ?? throw new ScanImageException(ScanImageError.Unreadable);
            return await ScanPhoto.ReadAsync(stream, release: null, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or Java.Lang.Exception)
        {
            throw new ScanImageException(ScanImageError.Unreadable, exception);
        }
    }
}
