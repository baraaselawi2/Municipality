using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Categories;
using Municipality.Citizen.Permissions;

namespace Municipality.Citizen.Categories;

public class CitizenCategoriesAppService : MunicipalityCitizenAppService, ICitizenCategoriesAppService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISubCategoryRepository _subCategoryRepository;

    public CitizenCategoriesAppService(
        ICategoryRepository categoryRepository,
        ISubCategoryRepository subCategoryRepository)
    {
        _categoryRepository = categoryRepository;
        _subCategoryRepository = subCategoryRepository;
    }

    [Authorize(MunicipalityCitizenPermissions.Categories.View)]
    public async Task<List<CitizenCategoryDto>> GetListAsync()
    {
        var categories = await _categoryRepository.GetListAsync(activeOnly: true);

        if (categories.Count == 0)
        {
            return new List<CitizenCategoryDto>();
        }

        var subCategories = await _subCategoryRepository.GetListAsync();

        return categories.Select(category => new CitizenCategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            SubCategories = subCategories
                .Where(x => x.CategoryId == category.Id && x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new CitizenSubCategoryDto
                {
                    Id = x.Id,
                    CategoryId = x.CategoryId,
                    Name = x.Name
                })
                .ToList()
        }).ToList();
    }
}
