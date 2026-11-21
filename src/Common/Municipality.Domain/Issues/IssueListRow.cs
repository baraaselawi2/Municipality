using System;
using System.Collections.Generic;

namespace Municipality.Issues;

/// <summary>
/// One issue as a list endpoint needs it: the parent's own columns, the two classification names,
/// the images and the open resolution attempt. Produced by <see cref="IIssueQueryStore"/> only, so a
/// read model never travels back into a write path.
/// </summary>
public sealed record IssueListRow
{
    public Guid Id { get; init; }

    public string TrackingNumber { get; init; } = string.Empty;

    public Guid CitizenId { get; init; }

    public Guid MunicipalityId { get; init; }

    public Guid? CurrentTeamId { get; init; }

    public Guid CategoryId { get; init; }

    public string? CategoryName { get; init; }

    public Guid SubCategoryId { get; init; }

    public string? SubCategoryName { get; init; }

    public double Latitude { get; init; }

    public double Longitude { get; init; }

    public string? Address { get; init; }

    /// <summary>
    /// The citizen's own text, as stored. It is null for every report filed before the field existed.
    /// </summary>
    public string? Description { get; init; }

    public IssuePriority? Priority { get; init; }

    public IssueStatus Status { get; init; }

    public DateTime? CompletedAt { get; init; }

    public DateTime CreationTime { get; init; }

    public List<IssueImageRow> Images { get; init; } = new();

    public Guid? OpenResolutionAttemptId { get; init; }

    /// <summary>
    /// The text of the last approved attempt, which is the outcome a citizen reads. The admin portals
    /// leave it unmapped; carrying it here saves the citizen list a second pass over the attempts.
    /// </summary>
    public string? ApprovedResolutionDescription { get; init; }
}
