using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Fortlaufende Nummer je Konto fuer jede gespeicherte Aenderung (Eintraege und Loeschmarkierungen), egal ob aus Abgleich oder REST-API.
/// Der Zaehler steht beim Konto. Die Zeile wird bis zum Ende der Transaktion gesperrt, so entstehen die Nummern in der
/// Reihenfolge, in der die Aenderungen sichtbar werden: ein Cursor ueberspringt nie etwas.
/// </summary>
internal static class ChangeNumbers
{
    public const string Number = "ChangeNumber";
    public const string Counter = "ChangeCounter";
    public const string PrunedUpTo = "PrunedUpTo";

    /// <summary>Spalte <c>change_number</c> (nicht Teil der Domain) und Index fuer das Abholen je Konto.</summary>
    public static EntityTypeBuilder<T> HasChangeNumber<T>(this EntityTypeBuilder<T> builder)
        where T : class
    {
        builder.Property<long>(Number).HasColumnName("change_number");
        builder.HasIndex("OwnerId", Number);
        return builder;
    }

    public static bool AnyPending(HusketyDbContext db) => Pending(db).Count > 0;

    public static async Task AssignAsync(HusketyDbContext db, CancellationToken cancellationToken)
    {
        foreach (var group in Pending(db).GroupBy(entry => (Guid)entry.Property("OwnerId").CurrentValue!))
        {
            var entries = group.ToList();
            var number = await ReserveAsync(db, group.Key, entries.Count, cancellationToken) - entries.Count + 1;
            foreach (var entry in entries)
            {
                entry.Property(Number).CurrentValue = number++;
            }
        }
    }

    private static List<EntityEntry> Pending(HusketyDbContext db) => db.ChangeTracker.Entries()
        .Where(entry => entry.State is EntityState.Added or EntityState.Modified && entry.Metadata.FindProperty(Number) is not null)
        .ToList();

    /// <summary>Erhoeht den Zaehler des Kontos um <paramref name="count"/> und liefert den neuen Stand.</summary>
    private static async Task<long> ReserveAsync(HusketyDbContext db, Guid ownerId, int count, CancellationToken cancellationToken)
    {
        var rows = await db.Database
            .SqlQuery<long>($"UPDATE users SET \"ChangeCounter\" = \"ChangeCounter\" + {count} WHERE \"Id\" = {ownerId} RETURNING \"ChangeCounter\" AS \"Value\"")
            .ToListAsync(cancellationToken);
        return rows.Count == 1 ? rows[0] : throw new InvalidOperationException("The account does not exist.");
    }
}
