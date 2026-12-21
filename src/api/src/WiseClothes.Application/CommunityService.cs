using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Community (invite beta, light/read-mostly): publish outfits, browse the
/// feed, like/save, and recreate a published outfit from the caller's own
/// closet. Feed DTOs reference cutout URLs only — never room photos.
/// </summary>
public sealed class CommunityService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    /// <summary>Creates the community service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    public CommunityService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Publishes an owned outfit to the feed.</summary>
    /// <param name="user">The author.</param>
    /// <param name="request">Outfit and caption.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created post.</returns>
    public async Task<CommunityPostDto> PublishAsync(User user, PublishPostRequest request, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await _db.Outfits
            .Include(o => o.Items).ThenInclude(i => i.ClosetItem!).ThenInclude(i => i.Images)
            .FirstOrDefaultAsync(o => o.Id == request.OutfitId && o.UserId == user.Id && !o.IsDeleted, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Outfit not found.");

        bool already = await _db.CommunityPosts
            .AnyAsync(p => p.OutfitId == outfit.Id && p.IsPublished, cancellationToken)
            .ConfigureAwait(false);
        if (already)
        {
            throw AppException.Conflict(ErrorCodes.ValidationFailed, "This outfit is already published.");
        }

        CommunityPost post = new CommunityPost
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            OutfitId = outfit.Id,
            Outfit = outfit,
            Caption = string.IsNullOrWhiteSpace(request.Caption) ? null : request.Caption.Trim(),
            IsPublished = true,
            CreatedAtUtc = _clock.UtcNow,
        };
        _db.CommunityPosts.Add(post);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await ToDtoAsync(post, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Lists the published feed, newest first.</summary>
    /// <param name="page">1-based page.</param>
    /// <param name="pageSize">Page size.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The feed page.</returns>
    public async Task<PagedResponse<CommunityPostDto>> FeedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        (int normalizedPage, int normalizedSize) = Mapping.NormalizePaging(page, pageSize);
        IQueryable<CommunityPost> query = _db.CommunityPosts
            .Include(p => p.User)
            .Include(p => p.Outfit).ThenInclude(o => o!.Items).ThenInclude(i => i.ClosetItem).ThenInclude(i => i!.Images)
            .Where(p => p.IsPublished);
        // Sort/page in memory: SQLite cannot ORDER BY DateTimeOffset.
        // Invite-beta feed volume is small; revisit with a sortable
        // timestamp strategy if the feed grows large.
        List<CommunityPost> all = await query.ToListAsync(cancellationToken).ConfigureAwait(false);
        int total = all.Count;
        List<CommunityPost> posts = all
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .ToList();

        List<CommunityPostDto> dtos = new List<CommunityPostDto>();
        foreach (CommunityPost post in posts)
        {
            dtos.Add(await ToDtoAsync(post, cancellationToken).ConfigureAwait(false));
        }

        return new PagedResponse<CommunityPostDto>(dtos, normalizedPage, normalizedSize, total);
    }

    /// <summary>Lists posts saved by the user.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Saved posts, newest first.</returns>
    public async Task<IReadOnlyList<CommunityPostDto>> SavedAsync(User user, CancellationToken cancellationToken = default)
    {
        List<CommunitySave> loaded = await _db.CommunitySaves
            .Include(s => s.CommunityPost).ThenInclude(p => p!.User)
            .Include(s => s.CommunityPost).ThenInclude(p => p!.Outfit).ThenInclude(o => o!.Items).ThenInclude(i => i.ClosetItem).ThenInclude(i => i!.Images)
            .Where(s => s.UserId == user.Id && s.CommunityPost != null && s.CommunityPost.IsPublished)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<CommunitySave> saves = loaded.OrderByDescending(s => s.CreatedAtUtc).ToList();

        List<CommunityPostDto> dtos = new List<CommunityPostDto>();
        foreach (CommunitySave save in saves)
        {
            dtos.Add(await ToDtoAsync(save.CommunityPost!, cancellationToken).ConfigureAwait(false));
        }

        return dtos;
    }

    /// <summary>Unpublishes the caller's post.</summary>
    /// <param name="user">The author.</param>
    /// <param name="postId">Post id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task UnpublishAsync(User user, Guid postId, CancellationToken cancellationToken = default)
    {
        CommunityPost post = await _db.CommunityPosts
            .FirstOrDefaultAsync(p => p.Id == postId && p.UserId == user.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Post not found.");
        post.IsPublished = false;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Toggles a like on a published post.</summary>
    /// <param name="user">The user.</param>
    /// <param name="postId">Post id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New liked state and total count.</returns>
    public async Task<ToggleResponse> ToggleLikeAsync(User user, Guid postId, CancellationToken cancellationToken = default)
    {
        CommunityPost post = await GetPublishedAsync(postId, cancellationToken).ConfigureAwait(false);
        CommunityLike? like = await _db.CommunityLikes
            .FirstOrDefaultAsync(l => l.CommunityPostId == post.Id && l.UserId == user.Id, cancellationToken)
            .ConfigureAwait(false);
        bool active;
        if (like is null)
        {
            _db.CommunityLikes.Add(new CommunityLike { Id = Guid.NewGuid(), UserId = user.Id, CommunityPostId = post.Id, CreatedAtUtc = _clock.UtcNow });
            active = true;
        }
        else
        {
            _db.CommunityLikes.Remove(like);
            active = false;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        int count = await _db.CommunityLikes.CountAsync(l => l.CommunityPostId == post.Id, cancellationToken).ConfigureAwait(false);
        return new ToggleResponse(active, count);
    }

    /// <summary>Toggles a save on a published post.</summary>
    /// <param name="user">The user.</param>
    /// <param name="postId">Post id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New saved state and total count.</returns>
    public async Task<ToggleResponse> ToggleSaveAsync(User user, Guid postId, CancellationToken cancellationToken = default)
    {
        CommunityPost post = await GetPublishedAsync(postId, cancellationToken).ConfigureAwait(false);
        CommunitySave? save = await _db.CommunitySaves
            .FirstOrDefaultAsync(s => s.CommunityPostId == post.Id && s.UserId == user.Id, cancellationToken)
            .ConfigureAwait(false);
        bool active;
        if (save is null)
        {
            _db.CommunitySaves.Add(new CommunitySave { Id = Guid.NewGuid(), UserId = user.Id, CommunityPostId = post.Id, CreatedAtUtc = _clock.UtcNow });
            active = true;
        }
        else
        {
            _db.CommunitySaves.Remove(save);
            active = false;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        int count = await _db.CommunitySaves.CountAsync(s => s.CommunityPostId == post.Id, cancellationToken).ConfigureAwait(false);
        return new ToggleResponse(active, count);
    }

    /// <summary>
    /// Recreates a published outfit from the caller's closet: each source
    /// slot is matched to the caller's best item (category first, then
    /// color/occasion/season). Unmatched slots are reported, not hidden.
    /// </summary>
    /// <param name="user">The recreating user.</param>
    /// <param name="postId">Post id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new outfit and unmatched slots.</returns>
    public async Task<RecreateResponse> RecreateAsync(User user, Guid postId, CancellationToken cancellationToken = default)
    {
        CommunityPost post = await _db.CommunityPosts
            .Include(p => p.Outfit).ThenInclude(o => o!.Items).ThenInclude(i => i.ClosetItem)
            .FirstOrDefaultAsync(p => p.Id == postId && p.IsPublished, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Post not found.");

        List<ClosetItem> mine = await _db.ClosetItems
            .Include(i => i.Images)
            .Where(i => i.UserId == user.Id && !i.IsDeleted && !i.HasUnconfirmedTags)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        Outfit outfit = new Outfit
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = post.Outfit?.Title,
            Source = OutfitSource.CommunityRecreated,
            Occasion = post.Outfit?.Occasion ?? OccasionCode.Casual,
            Season = post.Outfit?.Season ?? SeasonCode.AllSeason,
            CreatedAtUtc = _clock.UtcNow,
        };
        List<GarmentCategory> unmatched = new List<GarmentCategory>();
        HashSet<Guid> used = new HashSet<Guid>();
        int order = 0;
        foreach (OutfitItem source in post.Outfit!.Items.OrderBy(i => i.SortOrder))
        {
            ClosetItem? sourceItem = source.ClosetItem;
            ClosetItem? best = mine
                .Where(i => i.Category == source.Slot && !used.Contains(i.Id))
                .OrderByDescending(i => MatchScore(i, sourceItem))
                .FirstOrDefault();
            if (best is null)
            {
                unmatched.Add(source.Slot);
                continue;
            }

            used.Add(best.Id);
            outfit.Items.Add(new OutfitItem
            {
                Id = Guid.NewGuid(),
                ClosetItemId = best.Id,
                ClosetItem = best,
                Slot = source.Slot,
                SortOrder = order++,
            });
        }

        if (outfit.Items.Count == 0)
        {
            throw AppException.Validation(ErrorCodes.ClosetIncomplete, "Your closet has no items matching this outfit.");
        }

        _db.Outfits.Add(outfit);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new RecreateResponse(Mapping.ToDto(outfit), unmatched);
    }

    /// <summary>Loads a published post or throws not_found.</summary>
    /// <param name="postId">Post id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The post.</returns>
    public async Task<CommunityPost> GetPublishedAsync(Guid postId, CancellationToken cancellationToken = default)
    {
        CommunityPost? post = await _db.CommunityPosts
            .FirstOrDefaultAsync(p => p.Id == postId && p.IsPublished, cancellationToken)
            .ConfigureAwait(false);
        if (post is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Post not found.");
        }

        return post;
    }

    private async Task<CommunityPostDto> ToDtoAsync(CommunityPost post, CancellationToken cancellationToken)
    {
        int likes = await _db.CommunityLikes.CountAsync(l => l.CommunityPostId == post.Id, cancellationToken).ConfigureAwait(false);
        OutfitDto outfit = post.Outfit is null
            ? new OutfitDto(post.OutfitId, null, OutfitSource.Manual, OccasionCode.Casual, SeasonCode.AllSeason, null, null, null, null, new List<OutfitItemDto>(), post.CreatedAtUtc)
            : Mapping.ToDto(post.Outfit);
        return new CommunityPostDto(
            post.Id,
            post.UserId,
            post.User?.DisplayName ?? string.Empty,
            post.Caption,
            outfit,
            likes);
    }

    private static double MatchScore(ClosetItem candidate, ClosetItem? source)
    {
        if (source is null)
        {
            return 0;
        }

        double score = 0;
        if (candidate.Category == source.Category)
        {
            score += 4;
        }

        if (candidate.Color == source.Color)
        {
            score += 3;
        }

        if (candidate.Season == source.Season)
        {
            score += 2;
        }

        if (candidate.GetOccasions().Intersect(source.GetOccasions()).Any())
        {
            score += 1;
        }

        return score;
    }
}
