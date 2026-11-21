using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class MarkWorkReadyDto
{
    [Required]
    public Guid IssueId { get; set; }
}
