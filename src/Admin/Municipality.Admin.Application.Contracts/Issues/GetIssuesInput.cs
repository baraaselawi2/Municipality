using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Issues;

public class GetIssuesInput : PagedAndSortedResultRequestDto
{
    public IssueStatus? Status { get; set; }

    public IssuePriority? Priority { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid? SubCategoryId { get; set; }

    public Guid? TeamId { get; set; }

    public Guid? MunicipalityId { get; set; }

    /// <summary>
    /// Matches the tracking number.
    /// </summary>
    [StringLength(IssueConsts.TrackingNumberMaxLength)]
    public string? Keyword { get; set; }

    public DateTime? CreatedFrom { get; set; }

    public DateTime? CreatedTo { get; set; }
}
