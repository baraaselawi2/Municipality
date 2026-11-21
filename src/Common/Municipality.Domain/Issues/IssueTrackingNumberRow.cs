using System;

namespace Municipality.Issues;

/// <summary>
/// The two columns a caller needs when it already holds issue ids: the reference a reader searches by,
/// and nothing else. Reachable only through <see cref="IIssueQueryStore"/>.
/// </summary>
public sealed record IssueTrackingNumberRow
{
    public Guid Id { get; init; }

    public string TrackingNumber { get; init; } = string.Empty;
}
