using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class RemoveUserFromOrganizationDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    public Guid OrganizationId { get; set; }
}
