using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Teams;

public interface ISupervisorTeamAssignmentRepository : IRepository<SupervisorTeamAssignment, Guid>
{
    Task<SupervisorTeamAssignment?> FindCurrentBySupervisorIdAsync(
        Guid supervisorId,
        CancellationToken cancellationToken = default);

    Task<SupervisorTeamAssignment?> FindCurrentByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);
}
