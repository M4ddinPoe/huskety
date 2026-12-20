namespace Huskety.Domain.Todos;

/// <summary>Mitgliedschaft eines Nutzers in einer Liste. Vorbereitung fuer geteilte Listen, wird noch nicht angezeigt.</summary>
public sealed record ListMember(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid ListId,
    Guid UserId,
    Stamped<ListRole> Role,
    Stamped<bool> Deleted)
{
    public static ListMember Create(Guid listId, Guid userId, ListRole role, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, listId, userId, new(role, now), new(false, now));
    }

    public ListMember ChangeRole(ListRole role, DateTimeOffset now) => this with { Role = Role.Set(role, now) };

    public ListMember MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
