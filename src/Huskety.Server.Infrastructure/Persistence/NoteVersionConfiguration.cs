using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class NoteVersionConfiguration : IEntityTypeConfiguration<NoteVersion>
{
    private const int _deviceMaxLength = 64;

    public void Configure(EntityTypeBuilder<NoteVersion> builder)
    {
        builder.ToTable("note_versions");
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(version => version.TaskId).HasColumnName("task_id");
        builder.Property(version => version.OwnerId).HasColumnName("owner_id");
        builder.Property(version => version.Text).HasColumnName("text").IsRequired();
        builder.Property(version => version.ChangedAt).HasColumnName("changed_at");
        builder.Property(version => version.Device).HasColumnName("device").HasMaxLength(_deviceMaxLength).IsRequired();
        builder.Property(version => version.KeptAt).HasColumnName("kept_at");
        builder.Ignore(version => version.ExpiresAt);
        builder.HasIndex(version => new { version.TaskId, version.KeptAt });
        builder.HasIndex(version => version.KeptAt);
        builder.HasOne<StoredTask>().WithMany().HasForeignKey(version => version.TaskId).OnDelete(DeleteBehavior.Cascade);
    }
}
