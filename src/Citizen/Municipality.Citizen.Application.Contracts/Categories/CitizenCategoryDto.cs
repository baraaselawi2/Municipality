using System;
using System.Collections.Generic;

namespace Municipality.Citizen.Categories;

public class CitizenCategoryDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<CitizenSubCategoryDto> SubCategories { get; set; } = new();
}
