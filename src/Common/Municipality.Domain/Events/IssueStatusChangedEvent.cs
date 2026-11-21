using System;
using Municipality.Issues;

namespace Municipality.Events;

public record IssueStatusChangedEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid MunicipalityId,
    Guid? TeamId,
    Guid CitizenId,
    IssueStatus FromStatus,
    IssueStatus ToStatus,
    DateTime ChangedAt);
