using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Issues;

namespace Municipality.EntityFrameworkCore.Issues;

public class EfCoreIssueRepository
    : EfCoreRepository<MunicipalityDbContext, Issue, Guid>, IIssueRepository
{
    public EfCoreIssueRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Issue?> FindWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Include(x => x.Images)
            .Include(x => x.ResolutionAttempts)
            .ThenInclude(x => x.Attachments)
            .Include(x => x.TeamAssignments)
            .Include(x => x.StatusHistory)
            .Include(x => x.PriorityHistory)
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> TrackingNumberExistsAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .AnyAsync(x => x.TrackingNumber == trackingNumber, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Issue>> GetPagedListAsync(
        IssueListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default)
    {
        /* The default order the requirements fix: priority (most urgent first, untriaged last),
         * then the oldest report, with the id keeping the order stable. */
        return await (await FilterAsync(filter))
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Issue>> GetListAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Issue>> GetListWithAttemptsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .Include(x => x.ResolutionAttempts)
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<Issue>> FilterAsync(IssueListFilter filter)
    {
        return (await GetDbSetAsync())
            .WhereIf(filter.ScopedMunicipalityIds != null,
                x => filter.ScopedMunicipalityIds!.Contains(x.MunicipalityId))
            .WhereIf(filter.ScopedTeamIds != null,
                x => x.CurrentTeamId != null && filter.ScopedTeamIds!.Contains(x.CurrentTeamId.Value))
            .WhereIf(filter.CitizenId.HasValue, x => x.CitizenId == filter.CitizenId!.Value)
            .WhereIf(filter.Status.HasValue, x => x.Status == filter.Status!.Value)
            .WhereIf(filter.Priority.HasValue, x => x.Priority == filter.Priority!.Value)
            .WhereIf(filter.CategoryId.HasValue, x => x.CategoryId == filter.CategoryId!.Value)
            .WhereIf(filter.SubCategoryId.HasValue,
                x => x.SubCategoryId == filter.SubCategoryId!.Value)
            .WhereIf(filter.TeamId.HasValue, x => x.CurrentTeamId == filter.TeamId!.Value)
            .WhereIf(filter.MunicipalityId.HasValue,
                x => x.MunicipalityId == filter.MunicipalityId!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(filter.Keyword),
                x => x.TrackingNumber.Contains(filter.Keyword!))
            .WhereIf(filter.CreatedFrom.HasValue, x => x.CreationTime >= filter.CreatedFrom!.Value)
            .WhereIf(filter.CreatedTo.HasValue, x => x.CreationTime <= filter.CreatedTo!.Value)
            .WhereIf(filter.HasOpenResolutionAttempt.HasValue,
                x => x.ResolutionAttempts.Any(a => a.Status == ResolutionAttemptStatus.Submitted)
                     == filter.HasOpenResolutionAttempt!.Value);
    }
}
