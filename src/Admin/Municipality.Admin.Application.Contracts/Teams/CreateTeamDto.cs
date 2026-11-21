using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class CreateTeamDto
{
    [Required]
    public Guid MunicipalityId { get; set; }

    [Required]
    [StringLength(TeamConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
