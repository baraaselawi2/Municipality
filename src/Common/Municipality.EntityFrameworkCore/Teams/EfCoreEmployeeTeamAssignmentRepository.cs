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

public class EfCoreEmployeeTeamAssignmentRepository
    : EfCoreRepository<MunicipalityDbContext, EmployeeTeamAssignment, Guid>,
      IEmployeeTeamAssignmentRepository
{
    public EfCoreEmployeeTeamAssignmentRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<EmployeeTeamAssignment?> FindCurrentByEmployeeIdAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.EmployeeId == employeeId && x.EndedAt == null)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<EmployeeTeamAssignment?> FindCurrentAsync(
        Guid employeeId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.EmployeeId == employeeId && x.TeamId == teamId && x.EndedAt == null)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<EmployeeTeamAssignment>> GetCurrentListByTeamIdAsync(
        Guid teamId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .AsNoTracking()
            .Where(x => x.TeamId == teamId && x.EndedAt == null)
            .OrderBy(x => x.AssignedAt)
            .ThenBy(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetCurrentCountByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .CountAsync(x => x.TeamId == teamId && x.EndedAt == null, GetCancellationToken(cancellationToken));
    }
}
