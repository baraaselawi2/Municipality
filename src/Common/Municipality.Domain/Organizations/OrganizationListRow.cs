using System;

namespace Municipality.Organizations;

/// <summary>
/// The columns the organization endpoints answer with, which is the shape of
/// <c>OrganizationDto</c>. <see cref="HasBoundary"/> is the only fact the boundary columns give a list
/// row, and it is computed in SQL: a page of municipalities used to carry every stored polygon across
/// the wire so Application could compare it against null.
/// </summary>
public sealed record OrganizationListRow
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public OrganizationType Type { get; init; }

    public Guid? ParentOrganizationId { get; init; }

    public bool IsActive { get; init; }

    public bool HasBoundary { get; init; }
}
