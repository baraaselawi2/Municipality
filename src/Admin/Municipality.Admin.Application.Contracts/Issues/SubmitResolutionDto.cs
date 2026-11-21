using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;
using Volo.Abp.Content;

namespace Municipality.Admin.Issues;

public class SubmitResolutionDto
{
    [Required]
    public Guid IssueId { get; set; }

    [Required]
    [StringLength(IssueConsts.DescriptionMaxLength, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    public List<IRemoteStreamContent> Files { get; set; } = new();
}
