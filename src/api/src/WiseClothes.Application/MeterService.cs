using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Computes and enforces the monetization meters server-side. Scan and
/// closet limits apply to every user; only generation differs by tier.
/// Windows are evaluated in the user's local time zone.
/// </summary>
public sealed class MeterService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    /// <summary>Creates the meter service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    public MeterService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Gets the current meter snapshot for a user.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The snapshot.</returns>
    public async Task<MeterSummary> GetSummaryAsync(User user, CancellationToken cancellationToken = default)
    {
        TimeZoneInfo zone = MeterWindows.Resolve(user.TimeZoneId);
        DateTimeOffset now = _clock.UtcNow;
        (DateTimeOffset monthStart, DateTimeOffset monthEnd) = MeterWindows.ForLocalMonth(now, zone);
        (DateTimeOffset weekStart, DateTimeOffset weekEnd) = MeterWindows.ForLocalWeek(now, zone);

        // Count in memory after a user-filtered projection: DateTimeOffset
        // range predicates are not translatable on every provider (SQLite
        // cannot translate them), and per-user event volumes are small.
        List<DateTimeOffset> scanTimes = await _db.ScanUsageEvents
            .Where(e => e.UserId == user.Id)
            .Select(e => e.CountedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        int scans = scanTimes.Count(t => t >= monthStart && t < monthEnd);
        int closetCount = await _db.ClosetItems
            .CountAsync(i => i.UserId == user.Id && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        List<DateTimeOffset> generationTimes = await _db.GenerationUsageEvents
            .Where(e => e.UserId == user.Id)
            .Select(e => e.CountedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        int generations = generationTimes.Count(t => t >= weekStart && t < weekEnd);

        bool premium = user.IsPremiumAt(now);
        return new MeterSummary(
            scans,
            MeterLimits.MaxScansPerMonth,
            closetCount,
            MeterLimits.MaxClosetItems,
            generations,
            premium ? -1 : MeterLimits.FreeGenerationsPerWeek,
            premium);
    }

    /// <summary>Ensures one more closet slot is free.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the check.</returns>
    public async Task EnsureClosetSlotAsync(User user, CancellationToken cancellationToken = default)
    {
        int count = await _db.ClosetItems
            .CountAsync(i => i.UserId == user.Id && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        if (count >= MeterLimits.MaxClosetItems)
        {
            throw AppException.TooManyRequests(ErrorCodes.ClosetFull, "Closet item limit reached.");
        }
    }

    /// <summary>Ensures the monthly successful-scan meter has room.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the check.</returns>
    public async Task EnsureScanAvailableAsync(User user, CancellationToken cancellationToken = default)
    {
        MeterSummary summary = await GetSummaryAsync(user, cancellationToken).ConfigureAwait(false);
        if (summary.ScansUsedThisMonth >= summary.ScansLimitPerMonth)
        {
            throw AppException.TooManyRequests(ErrorCodes.ScanLimitReached, "Monthly scan limit reached.");
        }
    }

    /// <summary>
    /// Ensures <paramref name="count"/> generated outfits can be shown.
    /// Premium is unlimited; free users are capped per local week. Each
    /// outfit shown counts (a 3-outfit result costs 3).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="count">Outfits about to be shown.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the check.</returns>
    public async Task EnsureGenerationsAvailableAsync(User user, int count, CancellationToken cancellationToken = default)
    {
        MeterSummary summary = await GetSummaryAsync(user, cancellationToken).ConfigureAwait(false);
        if (summary.IsPremium)
        {
            return;
        }

        int remaining = summary.GenerationsLimitThisWeek - summary.GenerationsUsedThisWeek;
        if (count > remaining)
        {
            throw AppException.TooManyRequests(
                ErrorCodes.GenerationLimitReached,
                $"Only {remaining} generated outfit(s) remain this week. Premium removes this limit.");
        }
    }
}
