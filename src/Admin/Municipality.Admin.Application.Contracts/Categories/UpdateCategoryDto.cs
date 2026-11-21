using System.ComponentModel.DataAnnotations;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class UpdateCategoryDto
{
    [Required]
    [StringLength(CategoryConsts.NameMaxLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Null keeps the current activation state.
    /// </summary>
    public bool? IsActive { get; set; }
}
