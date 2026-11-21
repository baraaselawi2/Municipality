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

    public async Task<List<Organization>> GetDescendantsAsync(
        Guid ancestorId,
        OrganizationType? type = null,
        CancellationToken cancellationToken = default)
    {
        /* One query per level instead of a recursive CTE: the supported chain is
         * Ministry -> Governorate -> Municipality, so this is at most two round trips.
         * Deactivated nodes stay visible; scope must not depend on IsActive. */
        var dbSet = await GetDbSetAsync();
        var ct = GetCancellationToken(cancellationToken);

        var descendants = new List<Organization>();
        var visited = new HashSet<Guid> { ancestorId };
        var frontier = new List<Guid?> { ancestorId };

        while (frontier.Count > 0)
        {
            var parents = frontier;

            var children = await dbSet
                .Where(x => x.ParentOrganizationId != null && parents.Contains(x.ParentOrganizationId))
                .ToListAsync(ct);

            /* Only newly seen nodes extend the frontier, so damaged parent data cannot loop here. */
            frontier = new List<Guid?>();

            foreach (var child in children)
            {
                if (visited.Add(child.Id))
                {
                    descendants.Add(child);
                    frontier.Add(child.Id);
                }
            }
        }

        return descendants
            .Where(x => !type.HasValue || x.Type == type.Value)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToList();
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

    public async Task<List<Organization>> GetPagedListAsync(
        OrganizationListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountAsync(
        OrganizationListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<Organization>> FilterAsync(OrganizationListFilter filter)
    {
        /* ScopedOrganizationIds arrives from the caller's resolved scope, never from the request. */
        return (await GetDbSetAsync())
            .WhereIf(filter.ScopedOrganizationIds != null,
                x => filter.ScopedOrganizationIds!.Contains(x.Id))
            .WhereIf(filter.Type.HasValue, x => x.Type == filter.Type!.Value)
            .WhereIf(filter.ParentOrganizationId.HasValue,
                x => x.ParentOrganizationId == filter.ParentOrganizationId!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(filter.Name), x => x.Name.Contains(filter.Name!))
            .WhereIf(filter.IsActive.HasValue, x => x.IsActive == filter.IsActive!.Value);
    }
}
