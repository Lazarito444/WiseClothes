using System.Text;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>Local filesystem object storage (dev default behind the port).</summary>
public sealed class LocalObjectStorage : IObjectStorage
{
    private readonly string _root;

    /// <summary>Creates the storage with a root directory.</summary>
    /// <param name="rootPath">Storage root (created when missing).</param>
    public LocalObjectStorage(string rootPath)
    {
        _root = Path.GetFullPath(string.IsNullOrWhiteSpace(rootPath) ? "data/uploads" : rootPath);
        Directory.CreateDirectory(_root);
    }

    /// <summary>Saves content under a folder and returns the storage key.</summary>
    /// <param name="folder">Logical folder.</param>
    /// <param name="fileName">File name inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The storage key relative to the root.</returns>
    public async Task<string> SaveAsync(string folder, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        string safeFolder = Sanitize(folder);
        string safeName = Sanitize(fileName);
        string directory = Path.Combine(_root, safeFolder);
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, safeName);
        await using (FileStream file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
        }

        return $"{safeFolder}/{safeName}";
    }

    /// <summary>Opens a stored object for reading.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing.</returns>
    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        string? path = Resolve(key);
        if (path is null || !File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    /// <summary>Deletes a stored object when present.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        string? path = Resolve(key);
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string? Resolve(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        string path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        string rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        return path.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private static string Sanitize(string value)
    {
        StringBuilder builder = new StringBuilder();
        foreach (char c in value)
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '/' || c == '\\' ? c : '_');
        }

        return builder.ToString().Trim('/', '\\');
    }
}
