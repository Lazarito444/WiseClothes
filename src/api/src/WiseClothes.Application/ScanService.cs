using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Scan intake and processing. Uploads return immediately with a Pending
/// job; a background processor tags the photo asynchronously. A scan counts
/// toward the monthly meter only when tagging succeeds — photos rejected
/// for a retake are free and their placeholder item is removed.
/// </summary>
public sealed class ScanService
{
    /// <summary>Maximum accepted upload size (10 MB).</summary>
    public const int MaxImageBytes = 10 * 1024 * 1024;

    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IObjectStorage _storage;
    private readonly MeterService _meters;

    /// <summary>Creates the scan service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="storage">Object storage port.</param>
    /// <param name="meters">Meter service.</param>
    public ScanService(IAppDbContext db, IClock clock, IObjectStorage storage, MeterService meters)
    {
        _db = db;
        _clock = clock;
        _storage = storage;
        _meters = meters;
    }

    /// <summary>Accepts a photo upload and queues it for tagging.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="image">Uploaded image stream.</param>
    /// <param name="contentType">Client-supplied content type.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created job and placeholder item ids.</returns>
    public async Task<ScanCreatedResponse> CreateScanAsync(User user, Stream image, string? contentType, CancellationToken cancellationToken = default)
    {
        if (image is null || image.Length == 0)
        {
            throw AppException.Validation(ErrorCodes.InvalidImage, "An image file is required.");
        }

        if (image.Length > MaxImageBytes)
        {
            throw AppException.Validation(ErrorCodes.ImageTooLarge, "Image exceeds the 10 MB limit.");
        }

        await _meters.EnsureClosetSlotAsync(user, cancellationToken).ConfigureAwait(false);
        await _meters.EnsureScanAvailableAsync(user, cancellationToken).ConfigureAwait(false);

        Guid itemId = Guid.NewGuid();
        string extension = ExtensionFor(contentType);
        string key = await _storage.SaveAsync(
            $"{user.Id}/{itemId}",
            $"original{extension}",
            image,
            cancellationToken).ConfigureAwait(false);

        ClosetItem item = new ClosetItem
        {
            Id = itemId,
            UserId = user.Id,
            Category = GarmentCategory.Top,
            Color = ColorCode.Unknown,
            Pattern = PatternCode.Unknown,
            Season = SeasonCode.AllSeason,
            Fit = FitCode.Unknown,
            SizeSystem = user.DefaultSizeSystem,
            HasUnconfirmedTags = true,
            CreatedAtUtc = _clock.UtcNow,
        };
        item.SetOccasions(new[] { OccasionCode.Casual });
        _db.ClosetItems.Add(item);
        _db.ItemImages.Add(new ItemImage
        {
            Id = Guid.NewGuid(),
            ClosetItemId = itemId,
            Role = ItemImageRole.Original,
            StorageKey = key,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType,
        });

        ScanJob job = new ScanJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ClosetItemId = itemId,
            Status = ScanStatus.Pending,
            CreatedAtUtc = _clock.UtcNow,
        };
        _db.ScanJobs.Add(job);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new ScanCreatedResponse(job.Id, itemId, job.Status.ToString());
    }

    /// <summary>Gets scan status (and the tagged item once ready).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="scanJobId">Job id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The status DTO.</returns>
    public async Task<ScanStatusResponse> GetScanAsync(User user, Guid scanJobId, CancellationToken cancellationToken = default)
    {
        ScanJob? job = await _db.ScanJobs
            .FirstOrDefaultAsync(j => j.Id == scanJobId && j.UserId == user.Id, cancellationToken)
            .ConfigureAwait(false);
        if (job is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Scan not found.");
        }

        ClosetItemDto? dto = null;
        if (job.Status == ScanStatus.Tagged && job.ClosetItemId.HasValue)
        {
            ClosetItem? item = await _db.ClosetItems
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == job.ClosetItemId.Value && !i.IsDeleted, cancellationToken)
                .ConfigureAwait(false);
            if (item is not null)
            {
                dto = Mapping.ToDto(item);
            }
        }

        return new ScanStatusResponse(job.Id, job.Status.ToString(), job.ErrorCode, dto);
    }

    /// <summary>Maps an image content type to a storage extension.</summary>
    /// <param name="contentType">MIME type.</param>
    /// <returns>The extension including the dot.</returns>
    public static string ExtensionFor(string? contentType)
    {
        string value = (contentType ?? string.Empty).ToLowerInvariant();
        if (value.Contains("png", StringComparison.Ordinal))
        {
            return ".png";
        }

        if (value.Contains("webp", StringComparison.Ordinal))
        {
            return ".webp";
        }

        if (value.Contains("gif", StringComparison.Ordinal))
        {
            return ".gif";
        }

        return ".jpg";
    }
}
