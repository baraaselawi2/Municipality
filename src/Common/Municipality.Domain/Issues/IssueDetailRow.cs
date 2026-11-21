using System;
using System.Collections.Generic;

namespace Municipality.Issues;

/// <summary>
/// The issue detail read model: one list row plus the four child collections the workflow keeps, each
/// in the order the screens show them.
///
/// The list row is a member rather than a base class on purpose: the store builds the shared part with
/// the same projection the lists use, so a detail can never disagree with the list it came from.
/// </summary>
public sealed record IssueDetailRow
{
    public IssueListRow Issue { get; init; } = new();

    public List<ResolutionAttemptRow> ResolutionAttempts { get; init; } = new();

    public List<IssueTeamAssignmentRow> TeamAssignments { get; init; } = new();

    public List<IssueStatusEventRow> StatusHistory { get; init; } = new();

    public List<IssuePriorityEventRow> PriorityHistory { get; init; } = new();
}
