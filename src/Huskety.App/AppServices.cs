namespace Huskety.App;

/// <summary>Vom Kopf (Desktop, Android) beim Start gesetzt; die App holt hier ihre ViewModels ab.</summary>
public static class AppServices
{
    private static Func<IServiceProvider>? _factory;

    public static IServiceProvider? Provider { get; private set; }

    /// <summary>Der Kopf gibt an, wie die Dienste gebaut werden; sie werden sofort einmal gebaut.</summary>
    public static void Configure(Func<IServiceProvider> factory)
    {
        _factory = factory;
        Provider = factory();
    }

    /// <summary>Baut alle Dienste neu (zum Beispiel nach einem Sprachwechsel) und gibt die alten frei.</summary>
    public static void Rebuild()
    {
        var old = Provider;
        Provider = (_factory ?? throw new InvalidOperationException("AppServices.Configure wurde nicht aufgerufen."))();
        (old as IDisposable)?.Dispose();
    }
}
