using System;

namespace Municipality.Events;

public record WorkReadyForReviewEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid TeamId,
    Guid EmployeeId,
    DateTime At);
