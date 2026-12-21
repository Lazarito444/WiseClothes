using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Persistence port implemented by the EF Core DbContext in Infrastructure.
/// Application services depend on this abstraction, never on EF types beyond
/// <see cref="DbSet{T}"/>.
/// </summary>
public interface IAppDbContext
{
    /// <summary>Gets the users set.</summary>
    DbSet<User> Users { get; }

    /// <summary>Gets the refresh tokens set.</summary>
    DbSet<RefreshToken> RefreshTokens { get; }

    /// <summary>Gets the invite codes set.</summary>
    DbSet<InviteCode> InviteCodes { get; }

    /// <summary>Gets the emailed single-use action tokens set.</summary>
    DbSet<UserActionToken> UserActionTokens { get; }

    /// <summary>Gets the closet items set.</summary>
    DbSet<ClosetItem> ClosetItems { get; }

    /// <summary>Gets the item images set.</summary>
    DbSet<ItemImage> ItemImages { get; }

    /// <summary>Gets the scan jobs set (also the v1 job queue).</summary>
    DbSet<ScanJob> ScanJobs { get; }

    /// <summary>Gets the outfits set.</summary>
    DbSet<Outfit> Outfits { get; }

    /// <summary>Gets the outfit items set.</summary>
    DbSet<OutfitItem> OutfitItems { get; }

    /// <summary>Gets the calendar entries set.</summary>
    DbSet<CalendarEntry> CalendarEntries { get; }

    /// <summary>Gets the community posts set.</summary>
    DbSet<CommunityPost> CommunityPosts { get; }

    /// <summary>Gets the community saves set.</summary>
    DbSet<CommunitySave> CommunitySaves { get; }

    /// <summary>Gets the community likes set.</summary>
    DbSet<CommunityLike> CommunityLikes { get; }

    /// <summary>Gets the scan usage meter events set.</summary>
    DbSet<ScanUsageEvent> ScanUsageEvents { get; }

    /// <summary>Gets the generation usage meter events set.</summary>
    DbSet<GenerationUsageEvent> GenerationUsageEvents { get; }

    /// <summary>Persists all pending changes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of state entries written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
