using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Organizations;

public interface IUserOrganizationAssignmentRepository : IRepository<UserOrganizationAssignment, Guid>
{
    Task<UserOrganizationAssignment?> FindCurrentByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<UserOrganizationAssignment>> GetPagedListByOrganizationIdAsync(
        Guid organizationId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Users currently bound to one organization, for notification fan-out.
    /// </summary>
    Task<List<UserOrganizationAssignment>> GetCurrentListByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
