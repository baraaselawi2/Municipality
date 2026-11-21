using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Organizations;
using Volo.Abp.Uow;

namespace Municipality.EntityFrameworkCore.Organizations;

/// <summary>
/// The projection side of the organization table. Each method names the columns its caller answers
/// with and nothing else, which matters here more than anywhere else in the schema: a boundary is one
/// unbounded text column, so a read that asks a question about the hierarchy must not carry the
/// polygons of the whole branch to answer it.
///
/// Scoping and order go through <see cref="OrganizationQueryFilter"/>, shared by the count, page and
/// row reads of this store, so a total is never computed over another set than the page above it.
///
/// The unit-of-work marker is what the repository used to bring along: a caller outside a request's
/// unit of work still gets a DbContext.
/// </summary>
public class EfCoreOrganizationQueryStore
    : IOrganizationQueryStore, ITransientDependency, IUnitOfWorkEnabled
{
    private readonly IDbContextProvider<MunicipalityDbContext> _dbContextProvider;

    public EfCoreOrganizationQueryStore(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<long> GetCountAsync(
        OrganizationListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await OrganizationQueryFilter.Apply(db.Organizations.AsNoTracking(), filter)
            .LongCountAsync(cancellationToken);
    }

    public async Task<List<OrganizationListRow>> GetListAsync(
        OrganizationListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await OrganizationQueryFilter.ApplyDefaultOrder(
                OrganizationQueryFilter.Apply(db.Organizations.AsNoTracking(), filter))
            .Select(ListRowProjection())
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationListRow?> GetListRowAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Organizations
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ListRowProjection())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<OrganizationListRow>> GetListRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Organizations
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(ListRowProjection())
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationScopeRow?> GetScopeRowAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Organizations
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ScopeRowProjection())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<OrganizationScopeRow>> GetScopeRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Organizations
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(ScopeRowProjection())
            .ToListAsync(cancellationToken);
    }

    public async Task<List<OrganizationScopeRow>> GetDescendantScopeRowsAsync(
        Guid ancestorId,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* One query per level instead of a recursive CTE: the supported chain is
         * Ministry -> Governorate -> Municipality, so this is at most two round trips.
         * Deactivated nodes stay in scope; visibility must not depend on IsActive. */
        var descendants = new List<OrganizationScopeRow>();
        var visited = new HashSet<Guid> { ancestorId };
        var frontier = new List<Guid?> { ancestorId };

        while (frontier.Count > 0)
        {
            var parents = frontier;

            var children = await db.Organizations
                .AsNoTracking()
                .Where(x => x.ParentOrganizationId != null && parents.Contains(x.ParentOrganizationId))
                .Select(x => new ScopeNode(x.Id, x.ParentOrganizationId, x.Type))
                .ToListAsync(cancellationToken);

            /* Only newly seen nodes extend the frontier, so damaged parent data cannot loop here. */
            frontier = new List<Guid?>();

            foreach (var child in children)
            {
                if (visited.Add(child.Id))
                {
                    descendants.Add(new OrganizationScopeRow { Id = child.Id, Type = child.Type });
                    frontier.Add(child.Id);
                }
            }
        }

        return descendants;
    }

    public async Task<List<OrganizationBoundaryRow>> GetOverlappingBoundaryRowsAsync(
        BoundaryEnvelope envelope,
        Guid? selfOrganizationId,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* The box test is the one this query used to run in memory after loading every municipality
         * with a polygon; here it narrows the rows instead, and a null envelope column fails the
         * comparison in SQL exactly as it failed it in C#. */
        return await db.Organizations
            .AsNoTracking()
            .Where(x => x.Type == OrganizationType.Municipality
                        && x.IsActive
                        && x.BoundaryWkt != null
                        && (selfOrganizationId == null || x.Id != selfOrganizationId)
                        && x.BoundaryMinLatitude <= envelope.MaxLatitude
                        && x.BoundaryMaxLatitude >= envelope.MinLatitude
                        && x.BoundaryMinLongitude <= envelope.MaxLongitude
                        && x.BoundaryMaxLongitude >= envelope.MinLongitude)
            .Select(BoundaryRowProjection())
            .ToListAsync(cancellationToken);
    }

    public async Task<List<OrganizationBoundaryRow>> GetBoundaryCandidatesAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* The envelope columns narrow the candidates in SQL; the exact test runs in memory on at
         * most the handful of municipalities whose bounding box contains the point. */
        return await db.Organizations
            .AsNoTracking()
            .Where(x => x.Type == OrganizationType.Municipality
                        && x.IsActive
                        && x.BoundaryWkt != null
                        && x.BoundaryMinLatitude <= latitude
                        && x.BoundaryMaxLatitude >= latitude
                        && x.BoundaryMinLongitude <= longitude
                        && x.BoundaryMaxLongitude >= longitude)
            .Select(BoundaryRowProjection())
            .ToListAsync(cancellationToken);
    }

    private static Expression<Func<Organization, OrganizationListRow>> ListRowProjection()
    {
        return x => new OrganizationListRow
        {
            Id = x.Id,
            Name = x.Name,
            Type = x.Type,
            ParentOrganizationId = x.ParentOrganizationId,
            IsActive = x.IsActive,
            /* The test the application layer used to run on the loaded text, moved to the side that
             * already has it. SetBoundary and ClearBoundary are the only writers, and they keep the
             * column either non-null or null, so "is there a polygon" is exactly this comparison. */
            HasBoundary = x.BoundaryWkt != null
        };
    }

    private static Expression<Func<Organization, OrganizationScopeRow>> ScopeRowProjection()
    {
        return x => new OrganizationScopeRow
        {
            Id = x.Id,
            Type = x.Type
        };
    }

    private static Expression<Func<Organization, OrganizationBoundaryRow>> BoundaryRowProjection()
    {
        return x => new OrganizationBoundaryRow
        {
            Id = x.Id,
            Name = x.Name,
            BoundaryWkt = x.BoundaryWkt
        };
    }

    /* The walk decides its next frontier from the parent column. Scope rows do not carry it, so the
     * column stays an infrastructure detail of this file. */
    private sealed record ScopeNode(Guid Id, Guid? ParentOrganizationId, OrganizationType Type);
}
