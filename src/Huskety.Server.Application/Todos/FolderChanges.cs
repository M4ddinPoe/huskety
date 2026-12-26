using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

internal sealed record FolderChanges(Change<string?> Name, Change<long?> SortOrder)
{
    private static readonly string[] _fields = ["name", "sortOrder"];

    public static FolderChanges From(JsonElement body, FieldErrors errors)
    {
        var reader = new PatchReader(body, _fields, errors);
        return new(reader.Text("name"), reader.Number("sortOrder"));
    }

    public static FolderChanges From(CreateFolderRequest request) =>
        new(Changes.Of(request.Name), Changes.Of(request.SortOrder));

    public void Apply(StoredFolder folder, Stamp stamp, FieldErrors errors)
    {
        if (Name.Present && Fields.Required(Name.Value, "name", Fields.NameMax, errors) is { } name)
        {
            folder.Rename(name, stamp.Now, stamp.Device);
        }

        if (!SortOrder.Present)
        {
            return;
        }

        if (SortOrder.Value is { } order)
        {
            folder.MoveTo(order, stamp.Now, stamp.Device);
        }
        else
        {
            errors.Add("sortOrder", "Must not be null.");
        }
    }
}
