using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

internal sealed record ListChanges(
    Change<string?> Name,
    Change<Guid?> FolderId,
    Change<string?> Color,
    Change<string?> Icon,
    Change<long?> SortOrder,
    Change<string?> SortMode)
{
    private static readonly string[] _fields = ["name", "folderId", "color", "icon", "sortOrder", "sortMode"];

    public static ListChanges From(JsonElement body, FieldErrors errors)
    {
        var reader = new PatchReader(body, _fields, errors);
        return new(reader.Text("name"), reader.Id("folderId"), reader.Text("color"), reader.Text("icon"), reader.Number("sortOrder"), reader.Text("sortMode"));
    }

    public static ListChanges From(CreateListRequest request) => new(
        Changes.Of(request.Name),
        Changes.Of(request.FolderId),
        Changes.Of(request.Color),
        Changes.Of(request.Icon),
        Changes.Of(request.SortOrder),
        Changes.Of(request.SortMode));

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
        ApplySortMode(list, stamp, errors);
    }

    private void ApplySortMode(StoredList list, Stamp stamp, FieldErrors errors)
    {
        if (!SortMode.Present)
        {
            return;
        }

        if (SortMode.Value is null)
        {
            list.SetSortMode(SortModes.Manual, stamp.Now, stamp.Device);
        }
        else if (SortModes.IsKnown(SortMode.Value))
        {
            list.SetSortMode(SortMode.Value, stamp.Now, stamp.Device);
        }
        else
        {
            errors.Add("sortMode", "Must be manual or due.");
        }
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
