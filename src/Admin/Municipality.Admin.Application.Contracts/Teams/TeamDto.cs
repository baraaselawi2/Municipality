using System;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class TeamDto
{
    public Guid Id { get; set; }

    public Guid MunicipalityId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
