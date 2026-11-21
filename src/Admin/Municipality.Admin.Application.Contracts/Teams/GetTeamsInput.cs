using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Teams;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Teams;

public class GetTeamsInput : PagedResultRequestDto
{
    public Guid? MunicipalityId { get; set; }

    [StringLength(TeamConsts.NameMaxLength)]
    public string? Name { get; set; }

    public bool? IsActive { get; set; }
}
