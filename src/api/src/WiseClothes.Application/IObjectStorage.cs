
namespace WiseClothes.Application;

/// <summary>Object storage port (local filesystem in dev, S3 later).</summary>
public interface IObjectStorage
{
    /// <summary>Saves content under a folder and returns the storage key.</summary>
    /// <param name="folder">Logical folder (e.g. user/item ids).</param>
    /// <param name="fileName">File name to use inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The storage key relative to the storage root.</returns>
    Task<string> SaveAsync(string folder, string fileName, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Opens a stored object for reading.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing. Caller disposes it.</returns>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes a stored object when present.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}
