using System.ComponentModel.DataAnnotations;
using Municipality.Teams;

namespace Municipality.Admin.Teams;

public class UpdateTeamDto
{
    [Required]
    [StringLength(TeamConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
