using System;

namespace Municipality.Events;

public record ResolutionApprovedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid? TeamId,
    Guid SupervisorId,
    Guid CitizenId,
    Guid ResolutionAttemptId,
    DateTime ApprovedAt);
