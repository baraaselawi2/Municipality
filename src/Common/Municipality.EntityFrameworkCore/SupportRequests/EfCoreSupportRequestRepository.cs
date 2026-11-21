using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.SupportRequests;

namespace Municipality.EntityFrameworkCore.SupportRequests;

public class EfCoreSupportRequestRepository
    : EfCoreRepository<MunicipalityDbContext, SupportRequest, Guid>, ISupportRequestRepository
{
    public EfCoreSupportRequestRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<SupportRequest?> FindOpenAsync(
        Guid issueId,
        Guid fromOrganizationId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.IssueId == issueId
                        && x.FromOrganizationId == fromOrganizationId
                        && x.IsOpen)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<SupportRequest>> GetPagedListAsync(
        SupportRequestListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<SupportRequest>> GetListAsync(
        SupportRequestListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountAsync(
        SupportRequestListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<SupportRequest>> FilterAsync(SupportRequestListFilter filter)
    {
        /* A request is visible from either end of the ladder, never from the middle. The list, the
         * report tally and the count all read and never save, so they project untracked; the manager
         * reaches a request through FindAsync before it transitions one. */
        return (await GetDbSetAsync())
            .AsNoTracking()
            .WhereIf(filter.ScopedOrganizationIds != null,
                x => filter.ScopedOrganizationIds!.Contains(x.FromOrganizationId)
                     || filter.ScopedOrganizationIds!.Contains(x.ToOrganizationId))
            .WhereIf(filter.IssueId.HasValue, x => x.IssueId == filter.IssueId!.Value)
            .WhereIf(filter.FromOrganizationId.HasValue,
                x => x.FromOrganizationId == filter.FromOrganizationId!.Value)
            .WhereIf(filter.ToOrganizationId.HasValue,
                x => x.ToOrganizationId == filter.ToOrganizationId!.Value)
            .WhereIf(filter.Status.HasValue, x => x.Status == filter.Status!.Value)
            .WhereIf(filter.Priority.HasValue, x => x.Priority == filter.Priority!.Value);
    }
}
