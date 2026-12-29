using Huskety.App.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Sync;

internal static class AndroidSyncExtensions
{
    /// <summary>Das Protokoll fuer den Abgleich im Hintergrund (US-504); den Auftrag plant <see cref="BackgroundSyncWork"/> ein.</summary>
    public static IServiceCollection AddAndroidBackgroundSync(this IServiceCollection services)
    {
        services.AddSingleton<IBackgroundSyncLog, AndroidBackgroundSyncLog>();
        return services;
    }
}
