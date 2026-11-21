using System;

namespace Municipality.Events;

public record ResolutionSubmittedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid MunicipalityId,
    Guid TeamId,
    Guid SupervisorId,
    Guid ResolutionAttemptId,
    DateTime SubmittedAt);
