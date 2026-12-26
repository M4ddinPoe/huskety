using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class ListConfiguration : IEntityTypeConfiguration<StoredList>
{
    public void Configure(EntityTypeBuilder<StoredList> builder)
    {
        builder.ToTable("lists");
        builder.HasKey(list => list.Id);
        builder.Property(list => list.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(list => list.OwnerId).HasColumnName("owner_id");
        builder.Property(list => list.CreatedAt).HasColumnName("created_at");
        builder.Ignore(list => list.UpdatedAt);
        builder.HasVersionedText(list => list.Name, "name", FieldLimits.Name);
        builder.HasVersioned(list => list.FolderId, "folder_id");
        builder.HasVersionedOptionalText(list => list.Color, "color", FieldLimits.Key);
        builder.HasVersionedOptionalText(list => list.Icon, "icon", FieldLimits.Key);
        builder.HasVersioned(list => list.SortOrder, "sort_order");
        builder.HasVersionedText(list => list.SortMode, "sort_mode", FieldLimits.Key);
        builder.HasVersioned(list => list.Deleted, "deleted");
        builder.HasChangeNumber();
        builder.HasIndex(list => new { list.OwnerId, list.Id });
        builder.HasOne<User>().WithMany().HasForeignKey(list => list.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
