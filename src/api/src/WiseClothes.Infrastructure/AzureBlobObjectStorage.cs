using System.Text;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Azure Blob Storage adapter (production object storage). Keys mirror the
/// local adapter's folder/file layout; the container is created privately
/// on first use. Local development can point it at Azurite via
/// <c>UseDevelopmentStorage=true</c>.
/// </summary>
public sealed class AzureBlobObjectStorage : IObjectStorage
{
    private readonly BlobContainerClient _container;
    private readonly SemaphoreSlim _ensureLock = new SemaphoreSlim(1, 1);
    private bool _ensured;

    /// <summary>Creates the blob storage adapter.</summary>
    /// <param name="connectionString">Azure storage connection string.</param>
    /// <param name="containerName">Container name (created when missing).</param>
    public AzureBlobObjectStorage(string connectionString, string containerName)
    {
        BlobServiceClient service = new BlobServiceClient(connectionString);
        _container = service.GetBlobContainerClient(
            string.IsNullOrWhiteSpace(containerName) ? "wiseclothes" : containerName);
    }

    /// <summary>Saves content and returns the blob name as the storage key.</summary>
    /// <param name="folder">Logical folder.</param>
    /// <param name="fileName">File name inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The blob name.</returns>
    public async Task<string> SaveAsync(
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
        string key = Sanitize(folder) + "/" + Sanitize(fileName);
        BlobClient blob = _container.GetBlobClient(key);
        await blob.UploadAsync(content, overwrite: true, cancellationToken).ConfigureAwait(false);
        return key;
    }

    /// <summary>Opens a blob for reading, or null when missing.</summary>
    /// <param name="key">Blob name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing.</returns>
    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            BlobClient blob = _container.GetBlobClient(key);
            return await blob.OpenReadAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    /// <summary>Deletes a blob when present.</summary>
    /// <param name="key">Blob name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        await _container.GetBlobClient(key).DeleteIfExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (_ensured)
        {
            return;
        }

        await _ensureLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_ensured)
            {
                await _container.CreateIfNotExistsAsync(
                    PublicAccessType.None,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                _ensured = true;
            }
        }
        finally
        {
            _ensureLock.Release();
        }
    }

    private static string Sanitize(string value)
    {
        StringBuilder builder = new StringBuilder();
        foreach (char c in value.Replace('\\', '/'))
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '/' ? c : '_');
        }

        return builder.ToString().Trim('/');
    }
}
