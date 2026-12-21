
namespace WiseClothes.Application;

/// <summary>Accepted scan result; poll the scan job for tags (async by design).</summary>
/// <param name="ScanJobId">Scan job id.</param>
/// <param name="ClosetItemId">Placeholder item id.</param>
/// <param name="Status">Current scan status code.</param>
public sealed record ScanCreatedResponse(Guid ScanJobId, Guid ClosetItemId, string Status);
