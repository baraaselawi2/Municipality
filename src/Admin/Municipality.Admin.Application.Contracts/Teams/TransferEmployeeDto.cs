using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class TransferEmployeeDto
{
    [Required]
    public Guid EmployeeId { get; set; }

    [Required]
    public Guid TargetTeamId { get; set; }
}
