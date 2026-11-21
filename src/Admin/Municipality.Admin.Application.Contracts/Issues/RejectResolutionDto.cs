using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class RejectResolutionDto
{
    [Required]
    public Guid IssueId { get; set; }

    [Required]
    public Guid AttemptId { get; set; }

    [Required]
    [StringLength(IssueConsts.RejectionReasonMaxLength, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}
