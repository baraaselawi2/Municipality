using System;

namespace Municipality.Events;

public record IssueAssignedToTeamEvent(
    Guid IssueId,
    string TrackingNumber,
    Guid MunicipalityId,
    Guid TeamId,
    Guid? PreviousTeamId,
    DateTime AssignedAt);
