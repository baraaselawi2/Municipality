using System.Linq;
using Municipality.Organizations;

namespace Municipality.EntityFrameworkCore.Organizations;

/// <summary>
/// The one place the organization list predicate and the fixed list order are written. Keeping the
/// predicate in a single expression is what lets a read model be scoped exactly as wide as the query it
/// replaced and no wider — the guarantee lives here, not in a copy someone has to remember to update.
/// </summary>
internal static class OrganizationQueryFilter
{
    /* Name then id: the hierarchy is browsed by name, and the id keeps a page stable when two nodes
     * share one. */
    internal static IQueryable<Organization> ApplyDefaultOrder(IQueryable<Organization> query)
    {
        return query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id);
    }

    internal static IQueryable<Organization> Apply(IQueryable<Organization> query, OrganizationListFilter filter)
    {
        /* ScopedOrganizationIds arrives from the caller's resolved scope, never from the request. */
        return query
            .WhereIf(filter.ScopedOrganizationIds != null,
                x => filter.ScopedOrganizationIds!.Contains(x.Id))
            .WhereIf(filter.Type.HasValue, x => x.Type == filter.Type!.Value)
            .WhereIf(filter.ParentOrganizationId.HasValue,
                x => x.ParentOrganizationId == filter.ParentOrganizationId!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(filter.Name), x => x.Name.Contains(filter.Name!))
            .WhereIf(filter.IsActive.HasValue, x => x.IsActive == filter.IsActive!.Value);
    }
}
