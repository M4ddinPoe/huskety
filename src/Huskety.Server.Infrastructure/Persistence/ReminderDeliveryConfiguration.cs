using Huskety.Domain.Reminders;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class ReminderDeliveryConfiguration : IEntityTypeConfiguration<ReminderDelivery>
{
    public void Configure(EntityTypeBuilder<ReminderDelivery> builder)
    {
        builder.ToTable("reminder_deliveries");
        builder.HasKey(delivery => new { delivery.TaskId, delivery.ReminderAt });
        builder.Property(delivery => delivery.TaskId).HasColumnName("task_id");
        builder.Property(delivery => delivery.ReminderAt).HasColumnName("reminder_at").HasColumnType("timestamp without time zone");
        builder.Property(delivery => delivery.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        builder.Property(delivery => delivery.Attempts).HasColumnName("attempts");
        builder.Property(delivery => delivery.NextAttemptAt).HasColumnName("next_attempt_at");
        builder.Property(delivery => delivery.CreatedAt).HasColumnName("created_at");
        builder.Property(delivery => delivery.FinishedAt).HasColumnName("finished_at");
        builder.HasIndex(delivery => delivery.NextAttemptAt)
            .HasFilter($"status = '{nameof(ReminderDeliveryStatus.Pending)}'");
        builder.HasIndex(delivery => delivery.CreatedAt);
        builder.HasOne<StoredTask>().WithMany().HasForeignKey(delivery => delivery.TaskId).OnDelete(DeleteBehavior.Cascade);
    }
}
