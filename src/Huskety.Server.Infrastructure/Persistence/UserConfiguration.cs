using Huskety.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.UserName).HasMaxLength(AccountRules.MaxUserNameLength).IsRequired();
        builder.Property(user => user.NormalizedUserName).HasMaxLength(AccountRules.MaxUserNameLength).IsRequired();
        builder.Property(user => user.PasswordHash).IsRequired();
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(user => user.TimeZone).HasMaxLength(100);
        builder.HasIndex(user => user.NormalizedUserName).IsUnique();
    }
}
