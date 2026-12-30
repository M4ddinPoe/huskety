using Android.Content;
using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Scan;

internal static class AndroidScanExtensions
{
    /// <summary>US-603c: Fotos fuer den Scan kommen aus der Kamera-App oder dem Photo Picker.</summary>
    public static IServiceCollection AddAndroidScan(this IServiceCollection services, Context context) =>
        services.AddSingleton<IScanPhotoSource>(new AndroidScanPhotoSource(context));
}
