using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.SupportRequests;

public interface ISupportRequestRepository : IRepository<SupportRequest, Guid>
{
    Task<SupportRequest?> FindOpenAsync(
        Guid issueId,
        Guid fromOrganizationId,
        CancellationToken cancellationToken = default);

    Task<List<SupportRequest>> GetPagedListAsync(
        SupportRequestListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    Task<List<SupportRequest>> GetListAsync(
        SupportRequestListFilter filter,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        SupportRequestListFilter filter,
        CancellationToken cancellationToken = default);
}
