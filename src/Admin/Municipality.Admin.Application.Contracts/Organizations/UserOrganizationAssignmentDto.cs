using System;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class UserOrganizationAssignmentDto
{
    public Guid UserId { get; set; }

    public Guid OrganizationId { get; set; }

    public DateTime AssignedAt { get; set; }
}
