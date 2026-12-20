namespace Huskety.Domain.Todos;

/// <summary>Der einzige Nutzer, solange kein Server verbunden ist.</summary>
public static class LocalUser
{
    public static Guid Id { get; } = new("00000000-0000-0000-0000-000000000001");
}
