using Huskety.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    // Spaltenbreite aus der ersten Migration. Die Regeln fuer Namen sind enger, die Spalte bleibt unveraendert.
    private const int _userNameColumnLength = 100;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.UserName).HasMaxLength(_userNameColumnLength).IsRequired();
        builder.Property(user => user.NormalizedUserName).HasMaxLength(_userNameColumnLength).IsRequired();
        builder.Property(user => user.PasswordHash).IsRequired();
        builder.Property(user => user.SecurityStamp).HasMaxLength(64).IsRequired();
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(user => user.TimeZone).HasMaxLength(100);
        builder.Property<long>(ChangeNumbers.Counter);
        builder.Property<long>(ChangeNumbers.PrunedUpTo);
        builder.HasIndex(user => user.NormalizedUserName).IsUnique();
    }
}
