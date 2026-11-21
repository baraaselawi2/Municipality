using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Issues;

/// <summary>
/// The aggregate's own persistence: the full state machine for a transition, plus the pre-insert
/// collision check. Everything that only reports an issue's fields back is a read model on
/// <see cref="IIssueQueryStore"/>, not a method here.
/// </summary>
public interface IIssueRepository : IRepository<Issue, Guid>
{
    Task<Issue?> FindWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> TrackingNumberExistsAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default);
}
