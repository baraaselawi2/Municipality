using System;
using System.Collections.Generic;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class TeamMembersDto
{
    public Guid TeamId { get; set; }

    public TeamMemberDetailDto? Supervisor { get; set; }

    public List<TeamMemberDetailDto> Employees { get; set; } = new();

    public int EmployeeCount { get; set; }
}
