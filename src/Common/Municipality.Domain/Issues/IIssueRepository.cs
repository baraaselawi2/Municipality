using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Issues;

public interface IIssueRepository : IRepository<Issue, Guid>
{
    Task<Issue?> FindWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> TrackingNumberExistsAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default);

    Task<List<Issue>> GetPagedListAsync(
        IssueListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);

    Task<List<Issue>> GetListAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports need the resolution attempts of every issue in scope at once; the paged reads do not
    /// load them.
    /// </summary>
    Task<List<Issue>> GetListWithAttemptsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);
}
