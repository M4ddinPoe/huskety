using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Korrigiert <c>required</c> der Request-Schemata: Patch-Rumpfe sind JSON Merge Patches (alle Felder optional),
/// beim Anlegen sind nur Name bzw. Titel Pflicht, <c>id</c> und weitere Felder ergaenzt der Server.
/// </summary>
internal sealed class HusketyOpenApiSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly Dictionary<string, string[]> _requiredByType = new()
    {
        ["AccountPatchRequest"] = [],
        ["FolderPatchRequest"] = [],
        ["ListPatchRequest"] = [],
        ["TaskPatchRequest"] = [],
        ["CreateFolderRequest"] = ["name"],
        ["CreateListRequest"] = ["name"],
        ["CreateTaskRequest"] = ["title"],
    };

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (_requiredByType.TryGetValue(type.Name, out var required) && schema.Required is not null)
        {
            schema.Required.Clear();
            foreach (var name in required)
            {
                schema.Required.Add(name);
            }

            if (required.Length == 0)
            {
                schema.Required = null;
            }
        }

        return Task.CompletedTask;
    }
}
