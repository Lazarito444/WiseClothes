
namespace WiseClothes.Application;

/// <summary>Scan job status with the tagged item once ready.</summary>
/// <param name="ScanJobId">Scan job id.</param>
/// <param name="Status">Pending, Processing, Tagged, NeedsRetake, or Failed.</param>
/// <param name="ErrorCode">Language-neutral retake/error code, if any.</param>
/// <param name="Item">The tagged item when ready.</param>
public sealed record ScanStatusResponse(Guid ScanJobId, string Status, string? ErrorCode, ClosetItemDto? Item);
