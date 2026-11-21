using System.ComponentModel.DataAnnotations;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class UpdateSubCategoryDto
{
    [Required]
    [StringLength(CategoryConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public bool? IsActive { get; set; }
}
