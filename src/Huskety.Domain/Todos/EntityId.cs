namespace Huskety.Domain.Todos;

/// <summary>Erzeugt weltweit eindeutige, nach Zeit sortierbare Kennungen (UUIDv7).</summary>
public static class EntityId
{
    public static Guid New(TimeProvider time) => Guid.CreateVersion7(time.GetUtcNow());
}
