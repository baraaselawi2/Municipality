using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Categories;

public interface ICategoryRepository : IRepository<Category, Guid>
{
    Task<Category?> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<List<Category>> GetListAsync(
        bool? activeOnly = null,
        string? name = null,
        CancellationToken cancellationToken = default);
}
