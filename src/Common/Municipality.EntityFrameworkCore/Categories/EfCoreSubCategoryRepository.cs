using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Categories;

namespace Municipality.EntityFrameworkCore.Categories;

public class EfCoreSubCategoryRepository
    : EfCoreRepository<MunicipalityDbContext, SubCategory, Guid>, ISubCategoryRepository
{
    public EfCoreSubCategoryRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<SubCategory?> FindByNameAsync(
        Guid categoryId,
        string name,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.CategoryId == categoryId && x.Name == name)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<SubCategory>> GetByCategoryIdAsync(
        Guid categoryId,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.CategoryId == categoryId)
            .WhereIf(activeOnly.HasValue, x => x.IsActive == activeOnly!.Value)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<SubCategory>> GetListAsync(
        bool? activeOnly = null,
        string? name = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .WhereIf(activeOnly.HasValue, x => x.IsActive == activeOnly!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(name), x => x.Name.Contains(name!))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByCategoryIdAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        /* A plain delete of the category's children, so a soft-deleted category never leaves
         * orphaned subcategories that a new category with the same name would collide with. */
        await (await GetDbSetAsync())
            .Where(x => x.CategoryId == categoryId)
            .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
    }
}
