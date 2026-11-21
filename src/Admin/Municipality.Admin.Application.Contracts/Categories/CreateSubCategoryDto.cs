using System;
using System.ComponentModel.DataAnnotations;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class CreateSubCategoryDto
{
    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    [StringLength(CategoryConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
