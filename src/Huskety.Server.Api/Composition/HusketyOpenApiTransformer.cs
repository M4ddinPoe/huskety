using Huskety.Contracts;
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
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("bearer", document)] = [] }];
        MarkPublic(document);
        return Task.CompletedTask;
    }

    /// <summary>Login, Ersteinrichtung und Statusadressen brauchen keine Sitzung: ein leeres Requirement (<c>{}</c>) hebt die Vorgabe auf.</summary>
    private static void MarkPublic(OpenApiDocument document)
    {
        string[] publicPaths = [ApiRoutes.Info, ApiRoutes.SetupStatus, ApiRoutes.Setup, ApiRoutes.Login];
        foreach (var path in publicPaths)
        {
            if (document.Paths.TryGetValue(path, out var item) && item.Operations is { } operations)
            {
                foreach (var operation in operations.Values)
                {
                    operation.Security = [new OpenApiSecurityRequirement()];
                }
            }
        }
    }
}
