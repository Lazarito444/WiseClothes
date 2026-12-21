using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WiseClothes.Domain;

namespace WiseClothes.Application;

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
