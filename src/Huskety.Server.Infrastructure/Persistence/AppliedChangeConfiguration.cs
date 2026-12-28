using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class AppliedChangeConfiguration : IEntityTypeConfiguration<AppliedChange>
{
    public void Configure(EntityTypeBuilder<AppliedChange> builder)
    {
        builder.ToTable("applied_changes");
        builder.HasKey(change => new { change.OwnerId, change.ChangeId });
        builder.Property(change => change.ChangeId).HasColumnName("change_id").ValueGeneratedNever();
        builder.Property(change => change.OwnerId).HasColumnName("owner_id");
        builder.Property(change => change.AppliedAt).HasColumnName("applied_at");
        builder.Property(change => change.ClampedAt).HasColumnName("clamped_at");
        builder.HasIndex(change => change.AppliedAt);
        builder.HasOne<User>().WithMany().HasForeignKey(change => change.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
