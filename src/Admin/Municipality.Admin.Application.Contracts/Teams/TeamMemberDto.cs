using System;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

/// <summary>
/// The row produced by any team membership change: a supervisor or employee attached to a team.
/// </summary>
public class TeamMemberDto
{
    public Guid Id { get; set; }

    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public DateTime AssignedAt { get; set; }

    public Guid AssignedBy { get; set; }
}
