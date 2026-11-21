using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Organizations;

/// <summary>
/// The write side of the organization hierarchy: the nodes a command loads as entities, either because
/// a rule reads them (<see cref="GetChildrenAsync"/> answers "does this node still have children to
/// block it") or because the aggregate itself is then changed and saved. Everything that only reports
/// a node's columns answers through <see cref="IOrganizationQueryStore"/> instead.
/// </summary>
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

    Task<List<Organization>> GetByTypeAsync(
        OrganizationType type,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);
}
