using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Desktop.Scan;

internal static class DesktopScanExtensions
{
    /// <summary>US-603c: Am Desktop kommt das Foto fuer einen Scan aus der Dateiauswahl.</summary>
    public static IServiceCollection AddDesktopScan(this IServiceCollection services) =>
        services.AddSingleton<IScanPhotoSource, DesktopScanPhotoSource>();
}
