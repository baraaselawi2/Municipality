using System;

namespace Municipality.Issues;

/// <summary>A status-transition history row for a read model.</summary>
public sealed record IssueStatusEventRow
{
    public IssueStatus? FromStatus { get; init; }

    public IssueStatus ToStatus { get; init; }

    public DateTime ChangedAt { get; init; }

    public Guid? ChangedBy { get; init; }

    public string? Reason { get; init; }
}
