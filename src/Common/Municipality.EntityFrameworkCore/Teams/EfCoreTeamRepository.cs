using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Teams;

namespace Municipality.EntityFrameworkCore.Teams;

public class EfCoreTeamRepository
    : EfCoreRepository<MunicipalityDbContext, Team, Guid>, ITeamRepository
{
    public EfCoreTeamRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Team?> FindByNameAsync(
        Guid municipalityId,
        string name,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.MunicipalityId == municipalityId && x.Name == name)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> HasActiveTeamAsync(
        Guid municipalityId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.MunicipalityId == municipalityId && x.IsActive)
            .AnyAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Team>> GetPagedListAsync(
        TeamListFilter filter,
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
        TeamListFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(filter))
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<Team>> FilterAsync(TeamListFilter filter)
    {
        /* Reached only by the paged list and its count, neither of which saves, so the rows the
         * change tracker would keep for them are pure overhead. The manager's name checks and the
         * writes go through FindAsync/GetAsync, which stay tracked. */
        return (await GetDbSetAsync())
            .AsNoTracking()
            .WhereIf(filter.ScopedTeamIds != null, x => filter.ScopedTeamIds!.Contains(x.Id))
            .WhereIf(filter.MunicipalityId.HasValue, x => x.MunicipalityId == filter.MunicipalityId!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(filter.Name), x => x.Name.Contains(filter.Name!))
            .WhereIf(filter.IsActive.HasValue, x => x.IsActive == filter.IsActive!.Value);
    }
}
