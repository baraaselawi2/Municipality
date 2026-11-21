using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class RemoveEmployeeFromTeamDto
{
    [Required]
    public Guid TeamId { get; set; }

    [Required]
    public Guid EmployeeId { get; set; }
}
