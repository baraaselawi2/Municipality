using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class ApproveResolutionDto
{
    [Required]
    public Guid IssueId { get; set; }

    [Required]
    public Guid AttemptId { get; set; }
}
