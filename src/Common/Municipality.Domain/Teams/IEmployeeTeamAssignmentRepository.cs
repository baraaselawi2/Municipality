using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Teams;

public interface IEmployeeTeamAssignmentRepository : IRepository<EmployeeTeamAssignment, Guid>
{
    Task<EmployeeTeamAssignment?> FindCurrentByEmployeeIdAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task<EmployeeTeamAssignment?> FindCurrentAsync(
        Guid employeeId,
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<List<EmployeeTeamAssignment>> GetCurrentListByTeamIdAsync(
        Guid teamId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<int> GetCurrentCountByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);
}
