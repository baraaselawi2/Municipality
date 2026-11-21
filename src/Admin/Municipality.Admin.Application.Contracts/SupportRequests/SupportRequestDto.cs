using System;
using Municipality.SupportRequests;

namespace Municipality.Admin.SupportRequests;

public class SupportRequestDto
{
    public Guid Id { get; set; }

    public Guid IssueId { get; set; }

    public string? IssueTrackingNumber { get; set; }

    public Guid FromOrganizationId { get; set; }

    public string? FromOrganizationName { get; set; }

    public Guid ToOrganizationId { get; set; }

    public string? ToOrganizationName { get; set; }

    public SupportRequestPriority Priority { get; set; }

    public SupportRequestStatus Status { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string RequestedSupport { get; set; } = string.Empty;

    public string? Outcome { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? RespondedAt { get; set; }
}
