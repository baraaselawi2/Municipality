using System;
using Municipality.SupportRequests;

namespace Municipality.Events;

public record SupportRequestRespondedEvent(
    Guid SupportRequestId,
    Guid IssueId,
    string IssueTrackingNumber,
    Guid FromOrganizationId,
    Guid ToOrganizationId,
    SupportRequestStatus NewStatus,
    DateTime RespondedAt);
