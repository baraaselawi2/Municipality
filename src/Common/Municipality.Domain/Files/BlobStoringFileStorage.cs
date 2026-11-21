using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;

namespace Municipality.Files;

public class BlobStoringFileStorage : IFileStorage, ITransientDependency
{
    private readonly IBlobContainerFactory _blobContainerFactory;

    public BlobStoringFileStorage(IBlobContainerFactory blobContainerFactory)
    {
        _blobContainerFactory = blobContainerFactory;
    }

    public async Task SaveAsync(
        string containerName,
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        await _blobContainerFactory
            .Create(containerName)
            .SaveAsync(key, content, cancellationToken: cancellationToken);
    }

    public async Task<StoredFileContent?> OpenAsync(
        string containerName,
        string key,
        CancellationToken cancellationToken = default)
    {
        var stream = await _blobContainerFactory
            .Create(containerName)
            .GetOrNullAsync(key, cancellationToken: cancellationToken);

        if (stream == null)
        {
            return null;
        }

        /* BlobStoring keeps no content type; the row that references this key stores it, so the
         * caller supplies it when serving the download. */
        return new StoredFileContent(stream, "application/octet-stream");
    }

    public async Task DeleteAsync(
        string containerName,
        string key,
        CancellationToken cancellationToken = default)
    {
        await _blobContainerFactory
            .Create(containerName)
            .DeleteAsync(key, cancellationToken: cancellationToken);
    }
}
