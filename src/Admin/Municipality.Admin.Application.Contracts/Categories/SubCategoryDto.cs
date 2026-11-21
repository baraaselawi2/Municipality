using System;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class SubCategoryDto
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
