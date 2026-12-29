using System.Text.Json.Serialization;
using Huskety.Server.Application;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Huskety.Server.Api.Composition;

/// <summary>Composition Root des Servers: der einzige Ort, der Application und Infrastructure verbindet.</summary>
internal static class ServerCompositionExtensions
{
    public static WebApplicationBuilder AddHuskety(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        // Lazy, damit eine fehlende Einstellung als klare Startmeldung endet und Tests sie ueberschreiben koennen.
        services.AddSingleton(provider => HusketySettingsReader.Read(provider.GetRequiredService<IConfiguration>()));
        services.AddSingleton<IConfigureOptions<ForwardedHeadersOptions>, ForwardedHeadersSetup>();
        services.AddServerApplication();
        services.AddServerInfrastructure();
        services.AddHusketySecurity();
        services.AddHostedService<SyncMaintenanceService>();
        services.AddHostedService<ChangeListenerService>();
        services.AddHostedService<ReminderDeliveryService>();
        // Unbekannte Felder im Rumpf sind Fehler (wie beim PATCH), damit Tippfehler nicht still ignoriert werden.
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
        services.AddOpenApi(HusketyOpenApiTransformer.Version, options =>
        {
            options.AddDocumentTransformer<HusketyOpenApiTransformer>();
            options.AddSchemaTransformer<HusketyOpenApiSchemaTransformer>();
        });
        return builder;
    }
}
