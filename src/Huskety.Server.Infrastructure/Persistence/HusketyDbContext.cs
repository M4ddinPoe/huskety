using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

public sealed class HusketyDbContext(DbContextOptions<HusketyDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<AccessToken> AccessTokens => Set<AccessToken>();

    public DbSet<StoredFolder> Folders => Set<StoredFolder>();

    public DbSet<StoredList> Lists => Set<StoredList>();

    public DbSet<StoredTask> Tasks => Set<StoredTask>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HusketyDbContext).Assembly);
}
