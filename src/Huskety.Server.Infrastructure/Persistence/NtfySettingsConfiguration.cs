using Huskety.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class NtfySettingsConfiguration : IEntityTypeConfiguration<NtfySettings>
{
    public void Configure(EntityTypeBuilder<NtfySettings> builder)
    {
        builder.ToTable("ntfy_settings");
        builder.HasKey(settings => settings.UserId);
        builder.Property(settings => settings.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(settings => settings.ServerUrl).HasColumnName("server_url").HasMaxLength(NtfySettings.MaxServerUrlLength);
        builder.Property(settings => settings.Topic).HasColumnName("topic").HasMaxLength(NtfySettings.MaxTopicLength).IsRequired();
        builder.Property(settings => settings.ProtectedToken).HasColumnName("protected_token");
        builder.Property(settings => settings.HideTitle).HasColumnName("hide_title");
        builder.Property(settings => settings.LastError).HasColumnName("last_error").HasMaxLength(200);
        builder.Property(settings => settings.UpdatedAt).HasColumnName("updated_at");
        builder.HasOne<User>().WithOne().HasForeignKey<NtfySettings>(settings => settings.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
