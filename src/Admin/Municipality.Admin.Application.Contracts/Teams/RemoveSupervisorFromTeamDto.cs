using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class RemoveSupervisorFromTeamDto
{
    [Required]
    public Guid TeamId { get; set; }

    [Required]
    public Guid SupervisorId { get; set; }
}
