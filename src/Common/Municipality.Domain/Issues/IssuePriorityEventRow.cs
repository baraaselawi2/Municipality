using System;

namespace Municipality.Issues;

/// <summary>A priority-change history row for a read model.</summary>
public sealed record IssuePriorityEventRow
{
    public IssuePriority? FromPriority { get; init; }

    public IssuePriority ToPriority { get; init; }

    public DateTime ChangedAt { get; init; }

    public Guid ChangedBy { get; init; }
}
