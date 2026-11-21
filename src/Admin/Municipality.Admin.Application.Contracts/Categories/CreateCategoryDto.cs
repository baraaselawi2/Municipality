using System.ComponentModel.DataAnnotations;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class CreateCategoryDto
{
    [Required]
    [StringLength(CategoryConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
