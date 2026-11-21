using System;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssueTeamAssignmentDto
{
    public Guid TeamId { get; set; }

    public DateTime AssignedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public Guid AssignedBy { get; set; }
}
