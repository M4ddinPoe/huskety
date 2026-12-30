using Huskety.Domain.Accounts;
using Huskety.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class OwnAiSettingsConfiguration : IEntityTypeConfiguration<OwnAiSettings>
{
    public void Configure(EntityTypeBuilder<OwnAiSettings> builder)
    {
        builder.ToTable("own_ai_settings");
        builder.HasKey(settings => settings.UserId);
        builder.Property(settings => settings.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(settings => settings.BaseUrl).HasColumnName("base_url").HasMaxLength(AiSettings.MaxBaseUrlLength).IsRequired();
        builder.Property(settings => settings.Model).HasColumnName("model").HasMaxLength(AiSettings.MaxModelLength).IsRequired();
        builder.Property(settings => settings.ProtectedKey).HasColumnName("protected_key");
        builder.Property(settings => settings.UpdatedAt).HasColumnName("updated_at");
        builder.HasOne<User>().WithOne().HasForeignKey<OwnAiSettings>(settings => settings.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
