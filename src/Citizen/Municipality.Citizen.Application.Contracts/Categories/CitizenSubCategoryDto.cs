using System;

namespace Municipality.Citizen.Categories;

public class CitizenSubCategoryDto
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;
}
