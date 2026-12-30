using Huskety.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class AiSettingsConfiguration : IEntityTypeConfiguration<AiSettings>
{
    public void Configure(EntityTypeBuilder<AiSettings> builder)
    {
        builder.ToTable("ai_settings");
        builder.HasKey(settings => settings.Id);
        builder.Property(settings => settings.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(settings => settings.BaseUrl).HasColumnName("base_url").HasMaxLength(AiSettings.MaxBaseUrlLength).IsRequired();
        builder.Property(settings => settings.Model).HasColumnName("model").HasMaxLength(AiSettings.MaxModelLength).IsRequired();
        builder.Property(settings => settings.ProtectedKey).HasColumnName("protected_key");
        builder.Property(settings => settings.AllowOwnProviders).HasColumnName("allow_own_providers");
        builder.Property(settings => settings.UpdatedAt).HasColumnName("updated_at");
    }
}
