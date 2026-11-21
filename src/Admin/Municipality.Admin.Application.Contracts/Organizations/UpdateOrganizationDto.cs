using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class UpdateOrganizationDto
{
    [Required]
    [StringLength(OrganizationConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Null keeps the current classification.
    /// </summary>
    [EnumDataType(typeof(OrganizationType))]
    public OrganizationType? Type { get; set; }

    /// <summary>
    /// Null keeps the current parent. Naming a different organization moves the node, and only an
    /// unscoped caller can name no parent at all.
    /// </summary>
    public Guid? ParentOrganizationId { get; set; }
}
