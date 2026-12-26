using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

internal sealed record ListChanges(
    Change<string?> Name,
    Change<Guid?> FolderId,
    Change<string?> Color,
    Change<string?> Icon,
    Change<long?> SortOrder)
{
    private static readonly string[] _fields = ["name", "folderId", "color", "icon", "sortOrder"];

    public static ListChanges From(JsonElement body, FieldErrors errors)
    {
        var reader = new PatchReader(body, _fields, errors);
        return new(reader.Text("name"), reader.Id("folderId"), reader.Text("color"), reader.Text("icon"), reader.Number("sortOrder"));
    }

    public static ListChanges From(CreateListRequest request) => new(
        Changes.Of(request.Name),
        Changes.Of(request.FolderId),
        Changes.Of(request.Color),
        Changes.Of(request.Icon),
        Changes.Of(request.SortOrder));

    /// <summary>Wendet die Aenderungen an. Der Ordner muss vorher geprueft sein.</summary>
    public void Apply(StoredList list, Stamp stamp, FieldErrors errors)
    {
        if (Name.Present && Fields.Required(Name.Value, "name", Fields.NameMax, errors) is { } name)
        {
            list.Rename(name, stamp.Now, stamp.Device);
        }

        if (Color.Present)
        {
            list.SetColor(Fields.Optional(Color.Value?.Trim(), "color", Fields.KeyMax, errors), stamp.Now, stamp.Device);
        }

        if (Icon.Present)
        {
            list.SetIcon(Fields.Optional(Icon.Value?.Trim(), "icon", Fields.KeyMax, errors), stamp.Now, stamp.Device);
        }

        if (FolderId.Present)
        {
            list.MoveToFolder(FolderId.Value, stamp.Now, stamp.Device);
        }

        ApplySortOrder(list, stamp, errors);
    }

    private void ApplySortOrder(StoredList list, Stamp stamp, FieldErrors errors)
    {
        if (!SortOrder.Present)
        {
            return;
        }

        if (SortOrder.Value is { } order)
        {
            list.MoveTo(order, stamp.Now, stamp.Device);
        }
        else
        {
            errors.Add("sortOrder", "Must not be null.");
        }
    }
}
