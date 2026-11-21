using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class ReassignIssueTeamDto
{
    [Required]
    public Guid IssueId { get; set; }

    [Required]
    public Guid TeamId { get; set; }
}
