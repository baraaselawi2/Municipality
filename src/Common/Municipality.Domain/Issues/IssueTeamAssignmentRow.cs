using System;

namespace Municipality.Issues;

/// <summary>A team-assignment history row for a read model.</summary>
public sealed record IssueTeamAssignmentRow
{
    public Guid TeamId { get; init; }

    public DateTime AssignedAt { get; init; }

    public DateTime? EndedAt { get; init; }

    public Guid AssignedBy { get; init; }
}
