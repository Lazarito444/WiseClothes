using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>An opened item image ready to stream to the client.</summary>
/// <param name="Content">Image stream (caller disposes).</param>
/// <param name="ContentType">MIME content type.</param>
public sealed record ItemImageContent(Stream Content, string ContentType);

/// <summary>
/// Private digital closet operations: list/filter, manual entry, the
/// confirm/correct step for AI-suggested tags, deletion, and image access.
/// Images are visible to the owner, or to anyone for items published in a
/// community post (cutouts only in the feed DTOs; the file endpoint still
/// requires sign-in).
/// </summary>
public sealed class ClosetService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IObjectStorage _storage;
    private readonly MeterService _meters;

    /// <summary>Creates the closet service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="storage">Object storage port.</param>
    /// <param name="meters">Meter service.</param>
    public ClosetService(IAppDbContext db, IClock clock, IObjectStorage storage, MeterService meters)
    {
        _db = db;
        _clock = clock;
        _storage = storage;
        _meters = meters;
    }

    /// <summary>Lists closet items with optional filters, paged newest first.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="query">Filter and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    public async Task<PagedResponse<ClosetItemDto>> ListAsync(User user, ClosetListQuery query, CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = Mapping.NormalizePaging(query.Page, query.PageSize);
        IQueryable<ClosetItem> items = _db.ClosetItems
            .Include(i => i.Images)
            .Where(i => i.UserId == user.Id && !i.IsDeleted);
        if (query.Category.HasValue)
        {
            items = items.Where(i => i.Category == query.Category.Value);
        }

        if (query.UnconfirmedOnly)
        {
            items = items.Where(i => i.HasUnconfirmedTags);
        }

        // Closets are capped at 300 items, so filtering/sorting/paging in
        // memory is bounded and works on every provider (SQLite cannot
        // ORDER BY DateTimeOffset). This also makes TotalCount reflect the
        // occasion filter, which is evaluated from the stored code list.
        List<ClosetItem> all = await items.ToListAsync(cancellationToken).ConfigureAwait(false);
        List<ClosetItem> matching = new List<ClosetItem>();
        foreach (ClosetItem item in all)
        {
            if (query.Occasion.HasValue && !item.GetOccasions().Contains(query.Occasion.Value))
            {
                continue;
            }

            matching.Add(item);
        }

        List<ClosetItem> ordered = matching.OrderByDescending(i => i.CreatedAtUtc).ToList();
        List<ClosetItemDto> filtered = ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(Mapping.ToDto).ToList();
        return new PagedResponse<ClosetItemDto>(filtered, page, pageSize, matching.Count);
    }

    /// <summary>Loads one owned item with images.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="itemId">Item id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The item.</returns>
    public async Task<ClosetItem> GetOwnedAsync(User user, Guid itemId, CancellationToken cancellationToken = default)
    {
        ClosetItem? item = await _db.ClosetItems
            .Include(i => i.Images)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == user.Id && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        if (item is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Closet item not found.");
        }

        return item;
    }

    /// <summary>Creates a manually entered item (no photo required).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="request">Confirmed tags.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created item DTO.</returns>
    public async Task<ClosetItemDto> CreateManualAsync(User user, ItemTagsRequest request, CancellationToken cancellationToken = default)
    {
        await _meters.EnsureClosetSlotAsync(user, cancellationToken).ConfigureAwait(false);
        ClosetItem item = new ClosetItem
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            HasUnconfirmedTags = false,
            CreatedAtUtc = _clock.UtcNow,
        };
        ApplyTags(item, request);
        _db.ClosetItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(item);
    }

    /// <summary>
    /// Confirms or corrects tags. Used both to accept AI suggestions after a
    /// scan and to edit any item later; clears the unconfirmed flag.
    /// </summary>
    /// <param name="user">The owner.</param>
    /// <param name="itemId">Item id.</param>
    /// <param name="request">Confirmed tags.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated item DTO.</returns>
    public async Task<ClosetItemDto> UpdateTagsAsync(User user, Guid itemId, ItemTagsRequest request, CancellationToken cancellationToken = default)
    {
        ClosetItem item = await GetOwnedAsync(user, itemId, cancellationToken).ConfigureAwait(false);
        ApplyTags(item, request);
        item.HasUnconfirmedTags = false;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(item);
    }

    /// <summary>Soft-deletes an item (removes it from the closet count).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="itemId">Item id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(User user, Guid itemId, CancellationToken cancellationToken = default)
    {
        ClosetItem item = await GetOwnedAsync(user, itemId, cancellationToken).ConfigureAwait(false);
        item.IsDeleted = true;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Opens an item image for the owner, or for any signed-in user when the
    /// item appears in a published community post.
    /// </summary>
    /// <param name="user">The requesting user.</param>
    /// <param name="itemId">Item id.</param>
    /// <param name="role">Image role (case-insensitive name).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The image content.</returns>
    public async Task<ItemImageContent> OpenImageAsync(User user, Guid itemId, string role, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ItemImageRole>(role, ignoreCase: true, out ItemImageRole parsedRole))
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "Unknown image role.");
        }

        ClosetItem? item = await _db.ClosetItems
            .Include(i => i.Images)
            .FirstOrDefaultAsync(i => i.Id == itemId && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        if (item is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Item not found.");
        }

        if (item.UserId != user.Id)
        {
            bool published = await _db.CommunityPosts
                .AnyAsync(
                    p => p.IsPublished && p.Outfit != null && p.Outfit.Items.Any(oi => oi.ClosetItemId == itemId),
                    cancellationToken)
                .ConfigureAwait(false);
            if (!published)
            {
                throw AppException.NotFound(ErrorCodes.NotFound, "Item not found.");
            }
        }

        ItemImage? image = item.Images.FirstOrDefault(i => i.Role == parsedRole);
        if (image is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Image not found.");
        }

        Stream? stream = await _storage.OpenReadAsync(image.StorageKey, cancellationToken).ConfigureAwait(false);
        if (stream is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Image not found.");
        }

        return new ItemImageContent(stream, image.ContentType);
    }

    /// <summary>Applies a validated tag request onto an item.</summary>
    /// <param name="item">Target item.</param>
    /// <param name="request">Tags.</param>
    public static void ApplyTags(ClosetItem item, ItemTagsRequest request)
    {
        if (request.Occasions is null || request.Occasions.Count == 0)
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "At least one occasion is required.");
        }

        item.Category = request.Category;
        item.Color = request.Color;
        item.Pattern = request.Pattern;
        item.Season = request.Season;
        item.SetOccasions(request.Occasions.Distinct());
        item.Fit = request.Fit;
        item.SizeLabel = string.IsNullOrWhiteSpace(request.SizeLabel) ? null : request.SizeLabel.Trim();
        item.SizeSystem = request.SizeSystem;
        item.Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        item.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
    }
}
