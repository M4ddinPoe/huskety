using Huskety.Domain.Accounts;
using Huskety.Domain.Ai;
using Huskety.Domain.Reminders;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

public sealed class HusketyDbContext(DbContextOptions<HusketyDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<AccessToken> AccessTokens => Set<AccessToken>();

    public DbSet<NtfySettings> NtfySettings => Set<NtfySettings>();

    public DbSet<ReminderDelivery> ReminderDeliveries => Set<ReminderDelivery>();

    public DbSet<AiSettings> AiSettings => Set<AiSettings>();

    public DbSet<OwnAiSettings> OwnAiSettings => Set<OwnAiSettings>();

    public DbSet<StoredFolder> Folders => Set<StoredFolder>();

    public DbSet<StoredList> Lists => Set<StoredList>();

    public DbSet<StoredTask> Tasks => Set<StoredTask>();

    public DbSet<NoteVersion> NoteVersions => Set<NoteVersion>();

    public DbSet<Tombstone> Tombstones => Set<Tombstone>();

    public DbSet<AppliedChange> AppliedChanges => Set<AppliedChange>();

    /// <summary>Vergibt vor dem Speichern die Aenderungsnummern (siehe <see cref="ChangeNumbers"/>), in derselben Transaktion.</summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        NoteVersionKeeper.Collect(this);
        if (!ChangeNumbers.AnyPending(this) && !NoteVersionKeeper.AnyNew(this))
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        await using var own = Database.CurrentTransaction is null ? await Database.BeginTransactionAsync(cancellationToken) : null;
        await ChangeNumbers.AssignAsync(this, cancellationToken);
        await NoteVersionKeeper.TrimAsync(this, cancellationToken);
        var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        if (own is not null)
        {
            await own.CommitAsync(cancellationToken);
        }

        return saved;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HusketyDbContext).Assembly);
}
