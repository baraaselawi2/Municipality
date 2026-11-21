using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Teams;

namespace Municipality.EntityFrameworkCore.Teams;

public class EfCoreSupervisorTeamAssignmentRepository
    : EfCoreRepository<MunicipalityDbContext, SupervisorTeamAssignment, Guid>,
      ISupervisorTeamAssignmentRepository
{
    public EfCoreSupervisorTeamAssignmentRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<SupervisorTeamAssignment?> FindCurrentBySupervisorIdAsync(
        Guid supervisorId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.SupervisorId == supervisorId && x.EndedAt == null)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<SupervisorTeamAssignment?> FindCurrentByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.TeamId == teamId && x.EndedAt == null)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}
