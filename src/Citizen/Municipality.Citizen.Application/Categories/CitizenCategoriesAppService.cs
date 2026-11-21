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

        var subCategories = (await _subCategoryRepository
                .GetByCategoryIdsAsync(categories.Select(x => x.Id).ToList(), activeOnly: true))
            .GroupBy(x => x.CategoryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        /* The ordering stays here, in memory: this endpoint has always re-sorted the loaded children
         * with the culture comparer, so moving it into SQL would change which name comes first. */
        return categories.Select(category => new CitizenCategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            SubCategories = (subCategories.GetValueOrDefault(category.Id) ?? new List<SubCategory>())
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
