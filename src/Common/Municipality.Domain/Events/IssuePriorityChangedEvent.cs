using System;
using Municipality.Issues;

namespace Municipality.Events;

public record IssuePriorityChangedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid MunicipalityId,
    Guid? TeamId,
    IssuePriority? OldPriority,
    IssuePriority NewPriority,
    DateTime ChangedAt);
