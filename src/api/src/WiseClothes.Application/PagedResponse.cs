
namespace WiseClothes.Application;

/// <summary>Paged result envelope.</summary>
/// <typeparam name="T">Item type.</typeparam>
/// <param name="Items">Page items.</param>
/// <param name="Page">Current page (1-based).</param>
/// <param name="PageSize">Page size.</param>
/// <param name="TotalCount">Total matching items.</param>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
