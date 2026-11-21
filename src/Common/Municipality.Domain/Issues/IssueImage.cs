using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Municipality.Issues;

public class IssueImage : Entity<Guid>
{
    public string FileName { get; private set; }

    public string ContentType { get; private set; }

    public long FileSize { get; private set; }

    public string StorageKey { get; private set; }

    public DateTime CreationTime { get; private set; }

    protected IssueImage()
    {
        FileName = string.Empty;
        ContentType = string.Empty;
        StorageKey = string.Empty;
    }

    public IssueImage(
        Guid id,
        string fileName,
        string contentType,
        long fileSize,
        string storageKey,
        DateTime creationTime)
        : base(id)
    {
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), 256);
        ContentType = Check.NotNullOrWhiteSpace(contentType, nameof(contentType), 128);
        StorageKey = Check.NotNullOrWhiteSpace(storageKey, nameof(storageKey), 512);

        if (fileSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fileSize), "The file is empty.");
        }

        FileSize = fileSize;
        CreationTime = creationTime;
    }
}
