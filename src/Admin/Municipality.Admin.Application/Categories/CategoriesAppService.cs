using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Categories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Admin.Categories;

/// <summary>
/// Categories are global shared configuration: no scope applies, the permission decides. Reads
/// need Categories.View, every write needs Categories.Manage.
/// </summary>
public class CategoriesAppService : MunicipalityAdminAppService, ICategoriesAppService
{
    private readonly CategoryManager _categoryManager;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISubCategoryRepository _subCategoryRepository;

    public CategoriesAppService(
        CategoryManager categoryManager,
        ICategoryRepository categoryRepository,
        ISubCategoryRepository subCategoryRepository)
    {
        _categoryManager = categoryManager;
        _categoryRepository = categoryRepository;
        _subCategoryRepository = subCategoryRepository;
    }

    [Authorize(MunicipalityAdminPermissions.Categories.View)]
    public async Task<ListResultDto<CategoryDto>> GetListAsync(GetCategoriesInput input)
    {
        var categories = await _categoryRepository.GetListAsync(input.IsActive, input.Name);

        if (categories.Count == 0)
        {
            return new ListResultDto<CategoryDto>(new List<CategoryDto>());
        }

        var subCategories = await _subCategoryRepository.GetByCategoryIdsAsync(
            categories.Select(x => x.Id).ToList());

        var byCategory = subCategories
            .GroupBy(x => x.CategoryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return new ListResultDto<CategoryDto>(categories.Select(category => Map(
            category,
            byCategory.GetValueOrDefault(category.Id) ?? new List<SubCategory>())).ToList());
    }

    [Authorize(MunicipalityAdminPermissions.Categories.View)]
    public async Task<CategoryDto> GetAsync(Guid id)
    {
        var category = await GetCategoryAsync(id);

        return Map(category, await _subCategoryRepository.GetByCategoryIdAsync(id));
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto input)
    {
        return Map(await _categoryManager.CreateCategoryAsync(input.Name), new List<SubCategory>());
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryDto input)
    {
        var category = await _categoryManager.UpdateCategoryAsync(id, input.Name, input.IsActive);

        return Map(category, await _subCategoryRepository.GetByCategoryIdAsync(category.Id));
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task DeleteCategoryAsync(Guid id)
    {
        await _categoryManager.DeleteCategoryAsync(id);
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task<SubCategoryDto> CreateSubCategoryAsync(CreateSubCategoryDto input)
    {
        return Map(await _categoryManager.CreateSubCategoryAsync(input.CategoryId, input.Name));
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task<SubCategoryDto> UpdateSubCategoryAsync(Guid id, UpdateSubCategoryDto input)
    {
        return Map(await _categoryManager.UpdateSubCategoryAsync(id, input.Name, input.IsActive));
    }

    [Authorize(MunicipalityAdminPermissions.Categories.Manage)]
    public async Task DeleteSubCategoryAsync(Guid id)
    {
        await _categoryManager.DeleteSubCategoryAsync(id);
    }

    private async Task<Category> GetCategoryAsync(Guid id)
    {
        return await _categoryRepository.FindAsync(id)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private static CategoryDto Map(Category category, IReadOnlyCollection<SubCategory> subCategories)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            IsActive = category.IsActive,
            SubCategories = subCategories.Select(Map).ToList()
        };
    }

    private static SubCategoryDto Map(SubCategory subCategory)
    {
        return new SubCategoryDto
        {
            Id = subCategory.Id,
            CategoryId = subCategory.CategoryId,
            Name = subCategory.Name,
            IsActive = subCategory.IsActive
        };
    }
}
