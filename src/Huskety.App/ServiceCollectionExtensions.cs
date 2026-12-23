using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App;

public static class ServiceCollectionExtensions
{
    /// <summary>Registriert die ViewModels der gemeinsamen Oberflaeche.</summary>
    public static IServiceCollection AddAppViewModels(this IServiceCollection services)
    {
        services.AddSingleton<ListsViewModel>();
        services.AddSingleton<TasksViewModel>();
        services.AddSingleton<TodayViewModel>();
        services.AddSingleton<MainViewModel>();
        return services;
    }
}
