using System;

namespace Municipality.Issues;

/// <summary>An attachment row for a read model, without the storage key.</summary>
public sealed record ResolutionAttachmentRow
{
    public Guid Id { get; init; }

    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long FileSize { get; init; }
}
