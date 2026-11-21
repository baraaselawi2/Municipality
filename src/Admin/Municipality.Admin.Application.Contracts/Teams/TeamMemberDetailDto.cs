using System;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

/// <summary>
/// A current membership row with the member's display fields. The display fields are null when the
/// identity record no longer exists, so one deleted account does not hide the rest of the team.
/// </summary>
public class TeamMemberDetailDto
{
    public Guid Id { get; set; }

    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public string? UserName { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string? Email { get; set; }

    public DateTime AssignedAt { get; set; }

    public Guid AssignedBy { get; set; }
}
