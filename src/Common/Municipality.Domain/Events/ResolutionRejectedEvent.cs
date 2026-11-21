using System;

namespace Municipality.Events;

public record ResolutionRejectedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid? TeamId,
    Guid SupervisorId,
    Guid ResolutionAttemptId,
    string Reason,
    DateTime RejectedAt);
