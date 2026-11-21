using System;

namespace Municipality.Events;

public record SupportRequestCreatedEvent(
    Guid SupportRequestId,
    Guid IssueId,
    string IssueTrackingNumber,
    Guid FromOrganizationId,
    Guid ToOrganizationId,
    DateTime CreatedAt);
