using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Municipality.Categories;

namespace Municipality.Admin.Categories;

public interface ICategoriesAppService : IApplicationService
{
    Task<ListResultDto<CategoryDto>> GetListAsync(GetCategoriesInput input);

    Task<CategoryDto> GetAsync(Guid id);

    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto input);

    Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryDto input);

    Task DeleteCategoryAsync(Guid id);

    Task<SubCategoryDto> CreateSubCategoryAsync(CreateSubCategoryDto input);

    Task<SubCategoryDto> UpdateSubCategoryAsync(Guid id, UpdateSubCategoryDto input);

    Task DeleteSubCategoryAsync(Guid id);
}
