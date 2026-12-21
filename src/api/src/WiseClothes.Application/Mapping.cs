using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Entity-to-DTO mapping helpers shared by services and the API host.</summary>
public static class Mapping
{
    /// <summary>Builds the public item image URL for a role.</summary>
    /// <param name="itemId">Item id.</param>
    /// <param name="role">Image role.</param>
    /// <returns>Relative API URL.</returns>
    public static string ImageUrl(Guid itemId, ItemImageRole role) =>
        $"/api/v1/items/{itemId}/images/{role.ToString().ToLowerInvariant()}";

    /// <summary>Maps a closet item with its loaded images.</summary>
    /// <param name="item">Item entity.</param>
    /// <returns>The DTO.</returns>
    public static ClosetItemDto ToDto(ClosetItem item)
    {
        List<ItemImageDto> images = new List<ItemImageDto>();
        foreach (ItemImage image in item.Images)
        {
            images.Add(new ItemImageDto(
                image.Id,
                image.Role.ToString().ToLowerInvariant(),
                ImageUrl(item.Id, image.Role),
                image.Width,
                image.Height));
        }

        return new ClosetItemDto(
            item.Id,
            item.Category,
            item.Color,
            item.Pattern,
            item.Season,
            item.GetOccasions(),
            item.Fit,
            item.SizeLabel,
            item.SizeSystem,
            item.Brand,
            item.Notes,
            item.HasUnconfirmedTags,
            images,
            item.CreatedAtUtc);
    }

    /// <summary>Maps an outfit with loaded items and their closet items.</summary>
    /// <param name="outfit">Outfit entity.</param>
    /// <returns>The DTO.</returns>
    public static OutfitDto ToDto(Outfit outfit)
    {
        List<OutfitItemDto> items = new List<OutfitItemDto>();
        foreach (OutfitItem entry in outfit.Items.OrderBy(i => i.SortOrder))
        {
            ClosetItem? item = entry.ClosetItem;
            string? cutoutUrl = null;
            string? thumbnailUrl = null;
            if (item is not null)
            {
                foreach (ItemImage image in item.Images)
                {
                    if (image.Role == ItemImageRole.Cutout)
                    {
                        cutoutUrl = ImageUrl(item.Id, image.Role);
                    }
                    else if (image.Role == ItemImageRole.Thumbnail)
                    {
                        thumbnailUrl = ImageUrl(item.Id, image.Role);
                    }
                }
            }

            items.Add(new OutfitItemDto(
                entry.Id,
                entry.ClosetItemId,
                entry.Slot,
                item?.Category ?? entry.Slot,
                item?.Color ?? ColorCode.Unknown,
                cutoutUrl,
                thumbnailUrl,
                item?.HasUnconfirmedTags ?? false));
        }

        return new OutfitDto(
            outfit.Id,
            outfit.Title,
            outfit.Source,
            outfit.Occasion,
            outfit.Season,
            outfit.WeatherCityId,
            outfit.WeatherDate,
            outfit.WeatherTempMaxC,
            outfit.WeatherCondition,
            items,
            outfit.CreatedAtUtc);
    }

    /// <summary>Maps a calendar entry with its outfit.</summary>
    /// <param name="entry">Entry entity.</param>
    /// <returns>The DTO.</returns>
    public static CalendarEntryDto ToDto(CalendarEntry entry) => new CalendarEntryDto(
        entry.Id,
        entry.Date,
        entry.Kind,
        entry.Notes,
        entry.WeatherCityId,
        entry.WeatherTempMaxC,
        entry.WeatherCondition,
        ToDto(entry.Outfit!));

    /// <summary>Clamps paging inputs to sane bounds.</summary>
    /// <param name="page">Requested page.</param>
    /// <param name="pageSize">Requested size.</param>
    /// <returns>Normalized (page, pageSize).</returns>
    public static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        int normalizedPage = page < 1 ? 1 : page;
        int normalizedSize = pageSize < 1 ? 50 : Math.Min(pageSize, 200);
        return (normalizedPage, normalizedSize);
    }
}
