using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteListMemberRepository(ISqliteConnectionFactory connections)
    : SqliteRepository<ListMember>(connections), IListMemberRepository
{
    private static readonly string[] _columns =
    [
        "Id", "CreatedAt", "ListId", "UserId", "Role", "RoleUpdatedAt", "Deleted", "DeletedUpdatedAt",
    ];

    protected override string Table => "ListMembers";

    protected override IReadOnlyList<string> Columns => _columns;

    protected override void Bind(SqliteParameters parameters, ListMember entity)
    {
        parameters.Add("Id", entity.Id);
        parameters.Add("CreatedAt", entity.CreatedAt);
        parameters.Add("ListId", entity.ListId);
        parameters.Add("UserId", entity.UserId);
        parameters.AddStampedLocal("Role", entity.Role);
        parameters.AddStampedLocal("Deleted", entity.Deleted);
    }

    protected override ListMember Read(SqliteRow row) => new(
        row.Guid("Id"),
        row.Time("CreatedAt"),
        row.Guid("ListId"),
        row.Guid("UserId"),
        row.StampedLocal("Role", row.Enum<ListRole>),
        row.StampedLocal("Deleted", row.Bool));
}
