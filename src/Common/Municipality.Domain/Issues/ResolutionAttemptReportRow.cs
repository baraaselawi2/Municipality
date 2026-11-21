using System;

namespace Municipality.Issues;

/// <summary>
/// The columns the report tallies need from resolution attempts: the rejected count and the
/// verification duration.
/// </summary>
public sealed record ResolutionAttemptReportRow
{
    public ResolutionAttemptStatus Status { get; init; }

    public DateTime SubmittedAt { get; init; }

    public DateTime? VerifiedAt { get; init; }
}
