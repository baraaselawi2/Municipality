using System.ComponentModel.DataAnnotations;
using Municipality.SupportRequests;

namespace Municipality.Admin.SupportRequests;

public class RespondSupportRequestDto
{
    [Required]
    [StringLength(SupportRequestConsts.OutcomeMaxLength, MinimumLength = 3)]
    public string Outcome { get; set; } = string.Empty;
}
