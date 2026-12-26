using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class FolderConfiguration : IEntityTypeConfiguration<StoredFolder>
{
    public void Configure(EntityTypeBuilder<StoredFolder> builder)
    {
        builder.ToTable("folders");
        builder.HasKey(folder => folder.Id);
        builder.Property(folder => folder.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(folder => folder.OwnerId).HasColumnName("owner_id");
        builder.Property(folder => folder.CreatedAt).HasColumnName("created_at");
        builder.Ignore(folder => folder.UpdatedAt);
        builder.HasVersionedText(folder => folder.Name, "name", FieldLimits.Name);
        builder.HasVersioned(folder => folder.SortOrder, "sort_order");
        builder.HasVersioned(folder => folder.Deleted, "deleted");
        builder.HasChangeNumber();
        builder.HasIndex(folder => new { folder.OwnerId, folder.Id });
        builder.HasOne<User>().WithMany().HasForeignKey(folder => folder.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
