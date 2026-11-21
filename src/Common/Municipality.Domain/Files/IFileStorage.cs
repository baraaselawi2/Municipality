using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.BlobStoring;

namespace Municipality.Files;

/// <summary>
/// The only file access the application and domain layers see. The provider (today ABP
/// BlobStoring on the database container) is an infrastructure detail behind it.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(
        string containerName,
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<StoredFileContent?> OpenAsync(
        string containerName,
        string key,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string containerName,
        string key,
        CancellationToken cancellationToken = default);
}
