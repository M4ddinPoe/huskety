using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Huskety.Server.Api.Composition;

/// <summary>Titel, Version und Anmeldeverfahren der OpenAPI-Beschreibung. Ohne Server-Adressen, damit die Datei im Repo stabil bleibt.</summary>
internal sealed class HusketyOpenApiTransformer : IOpenApiDocumentTransformer
{
    public const string Version = "v1";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Huskety API",
            Version = Version,
            Description = "REST API of a self-hosted Huskety server. Log in with POST /api/v1/auth/login and send the token as "
                + "'Authorization: Bearer <token>'. PATCH requests are JSON Merge Patches.",
        };
        document.Servers = [];
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer" },
        };
        return Task.CompletedTask;
    }
}
