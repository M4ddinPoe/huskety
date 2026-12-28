using Huskety.Domain.Accounts;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class TaskConfiguration : IEntityTypeConfiguration<StoredTask>
{
    public void Configure(EntityTypeBuilder<StoredTask> builder)
    {
        builder.ToTable("tasks");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(task => task.OwnerId).HasColumnName("owner_id");
        builder.Property(task => task.CreatedAt).HasColumnName("created_at");
        builder.Ignore(task => task.UpdatedAt);
        builder.HasVersioned(task => task.ListId, "list_id");
        builder.HasVersionedText(task => task.Title, "title", FieldLimits.Title);
        builder.HasVersionedOptionalText(task => task.Note, "note", null);
        builder.HasVersioned(task => task.DueDate, "due_date");
        builder.HasVersioned(task => task.DueTime, "due_time");
        builder.HasVersioned(task => task.ReminderAt, "reminder_at", "timestamp without time zone");
        builder.HasVersioned(task => task.Completed, "completed");
        builder.HasVersioned(task => task.SortOrder, "sort_order");
        builder.HasVersioned(task => task.Deleted, "deleted");
        builder.HasVersioned(task => task.NoteVersionCount, "note_version_count");
        builder.HasChangeNumber();
        builder.HasIndex(task => new { task.OwnerId, task.Id });
        builder.HasOne<User>().WithMany().HasForeignKey(task => task.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
