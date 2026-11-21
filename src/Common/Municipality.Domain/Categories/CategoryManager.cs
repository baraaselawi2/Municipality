using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;

namespace Municipality.Categories;

/// <summary>
/// Category maintenance. Names are unique globally for categories and per category for
/// subcategories; the filtered unique indexes are the final word under concurrency.
/// </summary>
public class CategoryManager : DomainService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISubCategoryRepository _subCategoryRepository;
    private readonly IGuidGenerator _guidGenerator;

    public CategoryManager(
        ICategoryRepository categoryRepository,
        ISubCategoryRepository subCategoryRepository,
        IGuidGenerator guidGenerator)
    {
        _categoryRepository = categoryRepository;
        _subCategoryRepository = subCategoryRepository;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<Category> CreateCategoryAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();

        if (await _categoryRepository.FindByNameAsync(normalized, cancellationToken) != null)
        {
            throw new UserFriendlyException(
                "A category with this name already exists.",
                MunicipalityDomainErrorCodes.CategoryNameAlreadyTaken);
        }

        var category = new Category(_guidGenerator.Create(), normalized);

        await _categoryRepository.InsertAsync(category, autoSave: true, cancellationToken);

        return category;
    }

    public virtual async Task<Category> UpdateCategoryAsync(
        Guid id,
        string name,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetAsync(id, cancellationToken: cancellationToken);

        var normalized = name.Trim();

        if (!string.Equals(normalized, category.Name, StringComparison.OrdinalIgnoreCase))
        {
            var taken = await _categoryRepository.FindByNameAsync(normalized, cancellationToken);

            if (taken != null && taken.Id != category.Id)
            {
                throw new UserFriendlyException(
                    "A category with this name already exists.",
                    MunicipalityDomainErrorCodes.CategoryNameAlreadyTaken);
            }

            category.ChangeName(normalized);
        }

        if (isActive.HasValue)
        {
            category.SetIsActive(isActive.Value);
        }

        await _categoryRepository.UpdateAsync(category, autoSave: true, cancellationToken);

        return category;
    }

    /// <summary>
    /// Soft-deleting a category takes its subcategories with it; historical issues keep their
    /// stored ids and are never touched.
    /// </summary>
    public virtual async Task DeleteCategoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await _categoryRepository.GetAsync(id, cancellationToken: cancellationToken);

        await _subCategoryRepository.DeleteByCategoryIdAsync(id, cancellationToken);
        await _categoryRepository.DeleteAsync(id, autoSave: true, cancellationToken: cancellationToken);
    }

    public virtual async Task<SubCategory> CreateSubCategoryAsync(
        Guid categoryId,
        string name,
        CancellationToken cancellationToken = default)
    {
        /* A subcategory may only hang off a category the caller can already see; categories are
         * global, so "see" means "exists". */
        await _categoryRepository.GetAsync(categoryId, cancellationToken: cancellationToken);

        var normalized = name.Trim();

        if (await _subCategoryRepository.FindByNameAsync(categoryId, normalized, cancellationToken) != null)
        {
            throw new UserFriendlyException(
                "This category already has a subcategory with this name.",
                MunicipalityDomainErrorCodes.SubCategoryNameAlreadyTaken);
        }

        var subCategory = new SubCategory(_guidGenerator.Create(), categoryId, normalized);

        await _subCategoryRepository.InsertAsync(subCategory, autoSave: true, cancellationToken);

        return subCategory;
    }

    public virtual async Task<SubCategory> UpdateSubCategoryAsync(
        Guid id,
        string name,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var subCategory = await _subCategoryRepository.GetAsync(id, cancellationToken: cancellationToken);

        var normalized = name.Trim();

        if (!string.Equals(normalized, subCategory.Name, StringComparison.OrdinalIgnoreCase))
        {
            var taken = await _subCategoryRepository
                .FindByNameAsync(subCategory.CategoryId, normalized, cancellationToken);

            if (taken != null && taken.Id != subCategory.Id)
            {
                throw new UserFriendlyException(
                    "This category already has a subcategory with this name.",
                    MunicipalityDomainErrorCodes.SubCategoryNameAlreadyTaken);
            }

            subCategory.ChangeName(normalized);
        }

        if (isActive.HasValue)
        {
            subCategory.SetIsActive(isActive.Value);
        }

        await _subCategoryRepository.UpdateAsync(subCategory, autoSave: true, cancellationToken);

        return subCategory;
    }

    public virtual async Task DeleteSubCategoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await _subCategoryRepository.DeleteAsync(id, autoSave: true, cancellationToken: cancellationToken);
    }
}
