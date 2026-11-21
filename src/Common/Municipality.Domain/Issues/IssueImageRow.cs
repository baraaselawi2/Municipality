using System;

namespace Municipality.Issues;

/// <summary>An image row for a read model. Deliberately without the storage key.</summary>
public sealed record IssueImageRow
{
    public Guid Id { get; init; }

    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long FileSize { get; init; }

    public DateTime CreationTime { get; init; }
}
