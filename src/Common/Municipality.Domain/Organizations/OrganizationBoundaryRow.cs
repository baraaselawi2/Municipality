using System;

namespace Municipality.Organizations;

/// <summary>
/// A municipality's geometry. The envelope columns stay in SQL, where they narrow the candidates down
/// to the handful of polygons whose bounding box can contain a point; only the WKT itself has to be
/// read in memory, because that is the only shape a parser can work on. The name exists for the
/// overlap report, which quotes the municipality a new polygon collides with.
/// </summary>
public sealed record OrganizationBoundaryRow
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? BoundaryWkt { get; init; }
}
