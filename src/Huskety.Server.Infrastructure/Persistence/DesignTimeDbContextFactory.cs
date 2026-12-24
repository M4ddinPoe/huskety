using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Nur fuer <c>dotnet ef migrations add</c>. Es wird keine Verbindung aufgebaut, daher keine Zugangsdaten.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<HusketyDbContext>
{
    public HusketyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HusketyDbContext>()
            .UseNpgsql("Host=localhost;Database=huskety_design")
            .Options;
        return new HusketyDbContext(options);
    }
}
