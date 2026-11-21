using System;
using Municipality.SupportRequests;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.SupportRequests;

public class GetSupportRequestsInput : PagedAndSortedResultRequestDto
{
    public Guid? IssueId { get; set; }

    public Guid? FromOrganizationId { get; set; }

    public Guid? ToOrganizationId { get; set; }

    public SupportRequestStatus? Status { get; set; }

    public SupportRequestPriority? Priority { get; set; }
}
