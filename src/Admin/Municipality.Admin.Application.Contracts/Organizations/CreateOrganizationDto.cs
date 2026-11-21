using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class CreateOrganizationDto
{
    [Required]
    [StringLength(OrganizationConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(OrganizationType))]
    public OrganizationType Type { get; set; }

    public Guid? ParentOrganizationId { get; set; }
}
