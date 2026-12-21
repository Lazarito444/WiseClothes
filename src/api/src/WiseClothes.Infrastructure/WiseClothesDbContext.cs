using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// EF Core persistence for Postgres (production/dev via docker-compose) and
/// SQLite (tests, via <c>Database:Provider=Sqlite</c>). Enums are stored as
/// their language-neutral code strings so the mapping is provider identical
/// and codes stay stable in the database.
/// </summary>
public sealed class WiseClothesDbContext : DbContext, IAppDbContext
{
    /// <summary>Creates the context with DI-provided options.</summary>
    /// <param name="options">DbContext options.</param>
    public WiseClothesDbContext(DbContextOptions<WiseClothesDbContext> options)
        : base(options)
    {
    }

    /// <summary>Gets the users set.</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Gets the refresh tokens set.</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>Gets the invite codes set.</summary>
    public DbSet<InviteCode> InviteCodes => Set<InviteCode>();

    /// <summary>Gets the closet items set.</summary>
    public DbSet<ClosetItem> ClosetItems => Set<ClosetItem>();

    /// <summary>Gets the item images set.</summary>
    public DbSet<ItemImage> ItemImages => Set<ItemImage>();

    /// <summary>Gets the scan jobs set.</summary>
    public DbSet<ScanJob> ScanJobs => Set<ScanJob>();

    /// <summary>Gets the outfits set.</summary>
    public DbSet<Outfit> Outfits => Set<Outfit>();

    /// <summary>Gets the outfit items set.</summary>
    public DbSet<OutfitItem> OutfitItems => Set<OutfitItem>();

    /// <summary>Gets the calendar entries set.</summary>
    public DbSet<CalendarEntry> CalendarEntries => Set<CalendarEntry>();

    /// <summary>Gets the community posts set.</summary>
    public DbSet<CommunityPost> CommunityPosts => Set<CommunityPost>();

    /// <summary>Gets the community saves set.</summary>
    public DbSet<CommunitySave> CommunitySaves => Set<CommunitySave>();

    /// <summary>Gets the community likes set.</summary>
    public DbSet<CommunityLike> CommunityLikes => Set<CommunityLike>();

    /// <summary>Gets the scan usage meter events set.</summary>
    public DbSet<ScanUsageEvent> ScanUsageEvents => Set<ScanUsageEvent>();

    /// <summary>Gets the generation usage meter events set.</summary>
    public DbSet<GenerationUsageEvent> GenerationUsageEvents => Set<GenerationUsageEvent>();

    /// <summary>Configures string enum storage, lengths, and unique indexes.</summary>
    /// <param name="modelBuilder">Model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Email).HasMaxLength(320);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.DisplayName).HasMaxLength(120);
            entity.Property(u => u.Locale).HasMaxLength(16);
            entity.Property(u => u.TimeZoneId).HasMaxLength(64);
            entity.Property(u => u.PreferredCityId).HasMaxLength(64);
            entity.Property(u => u.StripeCustomerId).HasMaxLength(128);
            entity.Property(u => u.StripeSubscriptionId).HasMaxLength(128);
            entity.HasIndex(u => u.StripeCustomerId);
            entity.Property(u => u.SubscriptionTier).HasConversion<string>();
            entity.Property(u => u.TemperatureUnit).HasConversion<string>();
            entity.Property(u => u.DefaultSizeSystem).HasConversion<string>();
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.Property(t => t.TokenHash).HasMaxLength(128);
        });

        modelBuilder.Entity<InviteCode>(entity =>
        {
            entity.HasIndex(i => i.CodeHash).IsUnique();
            entity.Property(i => i.CodeHash).HasMaxLength(128);
        });

        modelBuilder.Entity<ClosetItem>(entity =>
        {
            entity.Property(i => i.Category).HasConversion<string>();
            entity.Property(i => i.Color).HasConversion<string>();
            entity.Property(i => i.Pattern).HasConversion<string>();
            entity.Property(i => i.Season).HasConversion<string>();
            entity.Property(i => i.Fit).HasConversion<string>();
            entity.Property(i => i.SizeSystem).HasConversion<string>();
            entity.Property(i => i.Occasions).HasMaxLength(256);
            entity.Property(i => i.SizeLabel).HasMaxLength(32);
            entity.Property(i => i.Brand).HasMaxLength(120);
            entity.HasIndex(i => new { i.UserId, i.IsDeleted, i.Category });
        });

        modelBuilder.Entity<ItemImage>(entity =>
        {
            entity.Property(i => i.Role).HasConversion<string>();
            entity.Property(i => i.StorageKey).HasMaxLength(512);
            entity.Property(i => i.ContentType).HasMaxLength(64);
        });

        modelBuilder.Entity<ScanJob>(entity =>
        {
            entity.Property(j => j.Status).HasConversion<string>();
            entity.Property(j => j.ErrorCode).HasMaxLength(64);
            entity.HasIndex(j => new { j.Status, j.CreatedAtUtc });
        });

        modelBuilder.Entity<Outfit>(entity =>
        {
            entity.Property(o => o.Source).HasConversion<string>();
            entity.Property(o => o.Occasion).HasConversion<string>();
            entity.Property(o => o.Season).HasConversion<string>();
            entity.Property(o => o.Title).HasMaxLength(200);
            entity.Property(o => o.WeatherCityId).HasMaxLength(64);
            entity.Property(o => o.WeatherCondition).HasMaxLength(64);
        });

        modelBuilder.Entity<OutfitItem>(entity =>
        {
            entity.Property(i => i.Slot).HasConversion<string>();
        });

        modelBuilder.Entity<CalendarEntry>(entity =>
        {
            entity.Property(e => e.Kind).HasConversion<string>();
            entity.Property(e => e.WeatherCityId).HasMaxLength(64);
            entity.Property(e => e.WeatherCondition).HasMaxLength(64);
            entity.HasIndex(e => new { e.UserId, e.Date });
        });

        modelBuilder.Entity<CommunityPost>(entity =>
        {
            entity.Property(p => p.Caption).HasMaxLength(1000);
            entity.HasIndex(p => new { p.IsPublished, p.CreatedAtUtc });
        });

        modelBuilder.Entity<CommunitySave>(entity =>
        {
            entity.HasIndex(s => new { s.UserId, s.CommunityPostId }).IsUnique();
        });

        modelBuilder.Entity<CommunityLike>(entity =>
        {
            entity.HasIndex(l => new { l.UserId, l.CommunityPostId }).IsUnique();
        });

        modelBuilder.Entity<ScanUsageEvent>(entity =>
        {
            entity.HasIndex(e => new { e.UserId, e.CountedAtUtc });
        });

        modelBuilder.Entity<GenerationUsageEvent>(entity =>
        {
            entity.HasIndex(e => new { e.UserId, e.CountedAtUtc });
        });
    }
}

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
