using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class TombstoneConfiguration : IEntityTypeConfiguration<Tombstone>
{
    private const int _kindMaxLength = 20;

    public void Configure(EntityTypeBuilder<Tombstone> builder)
    {
        builder.ToTable("tombstones");
        builder.HasKey(tombstone => new { tombstone.OwnerId, tombstone.Id });
        builder.Property(tombstone => tombstone.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(tombstone => tombstone.OwnerId).HasColumnName("owner_id");
        builder.Property(tombstone => tombstone.Kind).HasColumnName("kind").HasMaxLength(_kindMaxLength).IsRequired();
        builder.Property(tombstone => tombstone.RemovedAt).HasColumnName("removed_at");
        builder.HasChangeNumber();
        builder.HasIndex(tombstone => tombstone.RemovedAt);
        builder.HasOne<User>().WithMany().HasForeignKey(tombstone => tombstone.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
