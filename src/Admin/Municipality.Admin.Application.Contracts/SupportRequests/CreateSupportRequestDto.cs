using System;
using System.ComponentModel.DataAnnotations;
using Municipality.SupportRequests;

namespace Municipality.Admin.SupportRequests;

public class CreateSupportRequestDto
{
    [Required]
    public Guid IssueId { get; set; }

    [EnumDataType(typeof(SupportRequestPriority))]
    public SupportRequestPriority Priority { get; set; }

    [Required]
    [StringLength(SupportRequestConsts.ReasonMaxLength, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;

    [Required]
    [StringLength(SupportRequestConsts.RequestedSupportMaxLength, MinimumLength = 5)]
    public string RequestedSupport { get; set; } = string.Empty;
}
