using System;

namespace Municipality.Events;

public record IssueCreatedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid CitizenId,
    Guid MunicipalityId,
    Guid CategoryId,
    DateTime CreatedAt);
