using System;
using System.Collections.Generic;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public class CategoryDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public List<SubCategoryDto> SubCategories { get; set; } = new();
}
