using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Content;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace Municipality.Files;

/// <summary>
/// The one path a multipart upload takes: every file is inspected by its bytes, then written to
/// storage under a key the caller cannot choose, and only then handed to the domain as metadata.
/// Bytes are never transactional, so a failed write must be undone with <see cref="DeleteAsync"/>.
/// </summary>
public class FileAcceptor : ITransientDependency
{
    private readonly IFileStorage _fileStorage;
    private readonly IGuidGenerator _guidGenerator;

    public FileAcceptor(IFileStorage fileStorage, IGuidGenerator guidGenerator)
    {
        _fileStorage = fileStorage;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<List<StoredFile>> AcceptAsync(
        Guid issueId,
        string folder,
        IReadOnlyList<IRemoteStreamContent> files,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        if (files.Count > maxCount)
        {
            throw new UserFriendlyException(
                $"At most {maxCount} files are accepted here.",
                MunicipalityDomainErrorCodes.IssueImageLimitExceeded);
        }

        var accepted = new List<StoredFile>(files.Count);

        foreach (var file in files)
        {
            var id = _guidGenerator.Create();
            var key = BuildKey(issueId, folder, id);
            var fileName = SanitizeFileName(file.FileName);

            string contentType;
            long length;

            using (var content = file.GetStream())
            {
                length = content.Length;

                contentType = await ImageInspector.EnsureAcceptedImageAsync(
                    content,
                    length,
                    cancellationToken);

                await _fileStorage.SaveAsync(
                    MunicipalityFileContainers.Default,
                    key,
                    content,
                    contentType,
                    cancellationToken);
            }

            accepted.Add(new StoredFile(id, fileName, contentType, length, key));
        }

        return accepted;
    }

    public virtual async Task DeleteAsync(
        IReadOnlyList<StoredFile> saved,
        CancellationToken cancellationToken = default)
    {
        foreach (var file in saved)
        {
            await _fileStorage.DeleteAsync(
                MunicipalityFileContainers.Default,
                file.StorageKey,
                cancellationToken);
        }
    }

    public static string BuildKey(Guid issueId, string folder, Guid fileId)
    {
        return $"issues/{issueId}/{folder}/{fileId}";
    }

    private static string SanitizeFileName(string? fileName)
    {
        var trimmed = Path.GetFileName(fileName ?? string.Empty).Trim();

        if (trimmed.Length == 0)
        {
            return "file";
        }

        return trimmed.Length <= 256 ? trimmed : trimmed[..256];
    }
}
