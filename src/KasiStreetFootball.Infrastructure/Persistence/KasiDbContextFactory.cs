using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KasiStreetFootball.Infrastructure.Persistence;

public sealed class KasiDbContextFactory : IDesignTimeDbContextFactory<KasiDbContext>
{
    public KasiDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KasiDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;Database=KasiStreetFootball;Trusted_Connection=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(KasiDbContext).Assembly.FullName))
            .Options;
        return new KasiDbContext(options);
    }
}
