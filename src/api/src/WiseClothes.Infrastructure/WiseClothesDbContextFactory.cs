using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Design-time factory so <c>dotnet ef migrations</c> works without running
/// the API. Connection string comes from
/// <c>WISECLOTHES_CONNECTION_STRING</c> or defaults to the local compose DB.
/// </summary>
public sealed class WiseClothesDbContextFactory : IDesignTimeDbContextFactory<WiseClothesDbContext>
{
    /// <summary>Creates a context configured for Postgres migrations.</summary>
    /// <param name="args">Design-time arguments.</param>
    /// <returns>The context.</returns>
    public WiseClothesDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("WISECLOTHES_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=wiseclothes;Username=wiseclothes;Password=wiseclothes_dev";
        DbContextOptions<WiseClothesDbContext> options = new DbContextOptionsBuilder<WiseClothesDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new WiseClothesDbContext(options);
    }
}
