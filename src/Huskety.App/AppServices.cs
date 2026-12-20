namespace Huskety.App;

/// <summary>Vom Kopf (Desktop, Android) beim Start gesetzt; die App holt hier ihre ViewModels ab.</summary>
public static class AppServices
{
    public static IServiceProvider? Provider { get; set; }
}
