using System;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class OrganizationDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public OrganizationType Type { get; set; }

    public Guid? ParentOrganizationId { get; set; }

    public bool IsActive { get; set; }

    public bool HasBoundary { get; set; }
}
