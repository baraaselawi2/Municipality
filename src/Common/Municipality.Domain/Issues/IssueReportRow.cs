using System;

namespace Municipality.Issues;

/// <summary>
/// The columns the report tallies group by. Nothing else crosses the wire: no tracking numbers, no
/// addresses, no children.
/// </summary>
public sealed record IssueReportRow
{
    public IssueStatus Status { get; init; }

    public IssuePriority? Priority { get; init; }

    public Guid CategoryId { get; init; }

    public Guid? CurrentTeamId { get; init; }

    public Guid MunicipalityId { get; init; }

    public DateTime CreationTime { get; init; }

    public DateTime? CompletedAt { get; init; }
}
