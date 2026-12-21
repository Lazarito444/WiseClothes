using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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

/// <summary>
/// Polls Pending scan jobs and tags them. Hosted by the API (dev) and by the
/// standalone Worker; both share this service. Each job is processed in one
/// unit of work so the meter event is recorded atomically with the tags.
/// </summary>
public sealed class ScanProcessingService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IObjectStorage _storage;
    private readonly IAiTaggingService _ai;
    private readonly ILogger<ScanProcessingService> _logger;

    /// <summary>Creates the processing service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="storage">Object storage port.</param>
    /// <param name="ai">AI tagging port.</param>
    /// <param name="logger">Logger.</param>
    public ScanProcessingService(
        IAppDbContext db,
        IClock clock,
        IObjectStorage storage,
        IAiTaggingService ai,
        ILogger<ScanProcessingService> logger)
    {
        _db = db;
        _clock = clock;
        _storage = storage;
        _ai = ai;
        _logger = logger;
    }

    /// <summary>Processes at most one pending job.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True when a job was processed (more may be waiting).</returns>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        // Sort after materializing: SQLite cannot ORDER BY DateTimeOffset.
        // Pending jobs are few (queue depth), so this stays cheap.
        List<ScanJob> pending = await _db.ScanJobs
            .Where(j => j.Status == ScanStatus.Pending)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        ScanJob? job = pending.OrderBy(j => j.CreatedAtUtc).FirstOrDefault();
        if (job is null)
        {
            return false;
        }

        job.Status = ScanStatus.Processing;
        job.Attempts++;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        ClosetItem? item = job.ClosetItemId.HasValue
            ? await _db.ClosetItems.Include(i => i.Images).FirstOrDefaultAsync(i => i.Id == job.ClosetItemId.Value, cancellationToken).ConfigureAwait(false)
            : null;
        ItemImage? original = item?.Images.FirstOrDefault(i => i.Role == ItemImageRole.Original);
        if (item is null || original is null)
        {
            job.Status = ScanStatus.Failed;
            job.ErrorCode = "scan_item_missing";
            job.CompletedAtUtc = _clock.UtcNow;
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        try
        {
            Stream? stream = await _storage.OpenReadAsync(original.StorageKey, cancellationToken).ConfigureAwait(false);
            if (stream is null)
            {
                throw new InvalidOperationException("Stored original image is missing.");
            }

            using (stream)
            {
                AiTaggingResult result = await _ai.AnalyzeAsync(stream, cancellationToken).ConfigureAwait(false);
                if (!result.Success || result.Images is null)
                {
                    job.Status = ScanStatus.NeedsRetake;
                    job.ErrorCode = result.ErrorCode ?? "invalid_image";
                    job.CompletedAtUtc = _clock.UtcNow;
                    item.IsDeleted = true;
                    await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    return true;
                }

                ProcessedImages images = result.Images;

                // Replace the stored original with the resized JPEG, then add cutout/thumbnail.
                _db.ItemImages.Remove(original);
                string folder = $"{item.UserId}/{item.Id}";
                string originalKey = await SaveBytesAsync(folder, "original.jpg", images.OriginalJpeg, cancellationToken).ConfigureAwait(false);
                string cutoutKey = await SaveBytesAsync(folder, "cutout.png", images.CutoutPng, cancellationToken).ConfigureAwait(false);
                string thumbKey = await SaveBytesAsync(folder, "thumbnail.jpg", images.ThumbnailJpeg, cancellationToken).ConfigureAwait(false);

                _db.ItemImages.Add(new ItemImage { Id = Guid.NewGuid(), ClosetItemId = item.Id, Role = ItemImageRole.Original, StorageKey = originalKey, ContentType = "image/jpeg", Width = images.Width, Height = images.Height });
                _db.ItemImages.Add(new ItemImage { Id = Guid.NewGuid(), ClosetItemId = item.Id, Role = ItemImageRole.Cutout, StorageKey = cutoutKey, ContentType = "image/png", Width = images.Width, Height = images.Height });
                _db.ItemImages.Add(new ItemImage { Id = Guid.NewGuid(), ClosetItemId = item.Id, Role = ItemImageRole.Thumbnail, StorageKey = thumbKey, ContentType = "image/jpeg" });

                item.Category = result.Category;
                item.Color = result.Color;
                item.Pattern = result.Pattern;
                item.Season = result.Season;
                item.SetOccasions(new[] { result.Occasion });
                item.HasUnconfirmedTags = true;

                job.Status = ScanStatus.Tagged;
                job.ErrorCode = null;
                job.CompletedAtUtc = _clock.UtcNow;
                _db.ScanUsageEvents.Add(new ScanUsageEvent
                {
                    Id = Guid.NewGuid(),
                    UserId = job.UserId,
                    ClosetItemId = item.Id,
                    CountedAtUtc = _clock.UtcNow,
                });
                await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scan {ScanJobId} failed on attempt {Attempts}.", job.Id, job.Attempts);
            // Re-read state is already tracked; mark retry or terminal failure.
            if (job.Attempts >= 3)
            {
                job.Status = ScanStatus.Failed;
                job.ErrorCode = "scan_failed";
                job.CompletedAtUtc = _clock.UtcNow;
                item.IsDeleted = true;
            }
            else
            {
                job.Status = ScanStatus.Pending;
                job.ErrorCode = "scan_retrying";
            }

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
    }

    private async Task<string> SaveBytesAsync(string folder, string fileName, byte[] bytes, CancellationToken cancellationToken)
    {
        using (MemoryStream memory = new MemoryStream(bytes))
        {
            return await _storage.SaveAsync(folder, fileName, memory, cancellationToken).ConfigureAwait(false);
        }
    }
}
