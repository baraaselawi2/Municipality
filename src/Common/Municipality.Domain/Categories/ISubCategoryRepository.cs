using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Categories;

public interface ISubCategoryRepository : IRepository<SubCategory, Guid>
{
    Task<SubCategory?> FindByNameAsync(
        Guid categoryId,
        string name,
        CancellationToken cancellationToken = default);

    Task<List<SubCategory>> GetByCategoryIdAsync(
        Guid categoryId,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<List<SubCategory>> GetListAsync(
        bool? activeOnly = null,
        string? name = null,
        CancellationToken cancellationToken = default);

    Task DeleteByCategoryIdAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);
}
