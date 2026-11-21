using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Organizations;

public interface IOrganizationRepository : IRepository<Organization, Guid>
{
    Task<Organization?> FindByNameAsync(
        string name,
        OrganizationType type,
        CancellationToken cancellationToken = default);

    Task<List<Organization>> GetChildrenAsync(
        Guid parentId,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every organization below the given one, at any depth. Deactivated nodes are included:
    /// visibility must not depend on IsActive.
    /// </summary>
    Task<List<Organization>> GetDescendantsAsync(
        Guid ancestorId,
        OrganizationType? type = null,
        CancellationToken cancellationToken = default);

    Task<List<Organization>> GetByTypeAsync(
        OrganizationType type,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<List<Organization>> GetPagedListAsync(
        OrganizationListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        OrganizationListFilter filter,
        CancellationToken cancellationToken = default);
}
