using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Organizations;

namespace Municipality.EntityFrameworkCore.Organizations;

/// <summary>
/// The aggregate side of the organization table: everything here returns entities that a domain rule
/// then reads or changes. The list, the count, the subtree walk and the boundary reads live in
/// <see cref="EfCoreOrganizationQueryStore"/>, which projects columns instead of loading polygons.
/// </summary>
public class EfCoreOrganizationRepository
    : EfCoreRepository<MunicipalityDbContext, Organization, Guid>, IOrganizationRepository
{
    public EfCoreOrganizationRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Organization?> FindByNameAsync(
        string name,
        OrganizationType type,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.Name == name && x.Type == type)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Organization>> GetChildrenAsync(
        Guid parentId,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.ParentOrganizationId == parentId)
            .WhereIf(activeOnly.HasValue, x => x.IsActive == activeOnly!.Value)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Organization>> GetByTypeAsync(
        OrganizationType type,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.Type == type)
            .WhereIf(activeOnly.HasValue, x => x.IsActive == activeOnly!.Value)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
