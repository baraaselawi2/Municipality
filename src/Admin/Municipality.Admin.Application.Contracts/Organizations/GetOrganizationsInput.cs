using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Organizations;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Organizations;

public class GetOrganizationsInput : PagedResultRequestDto
{
    public OrganizationType? Type { get; set; }

    public Guid? ParentOrganizationId { get; set; }

    [StringLength(OrganizationConsts.NameMaxLength)]
    public string? Name { get; set; }

    public bool? IsActive { get; set; }
}
