using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Municipality.Issues;

/// <summary>
/// The read side of the issue aggregate. It answers the six questions the endpoints actually ask,
/// with only the columns those answers need, and never tracks what it returns.
///
/// This is not a repository: nothing here can be saved, and a row that came out of it must not be
/// handed to <see cref="IssueManager"/>. Reads take projections, writes take aggregates — that is the
/// whole boundary.
/// </summary>
public interface IIssueQueryStore
{
    /// <summary>The same predicate set and the same fixed order the paged endpoints use.</summary>
    Task<long> GetCountAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);

    Task<List<IssueListRow>> GetListAsync(
        IssueListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One issue in the shape a list shows it. A write endpoint answers with this after the aggregate
    /// has saved, so the response of a mutation is built by the same read model every other caller
    /// sees — there is no second shaping path that could report the change differently.
    /// </summary>
    Task<IssueListRow?> GetListRowAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IssueDetailRow?> GetDetailAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracking numbers for a set of ids the caller already has. A support request lists the reference
    /// of the issue it points at, which used to load that issue whole.
    /// </summary>
    Task<List<IssueTrackingNumberRow>> GetTrackingNumberRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<IssueFileReferenceRow?> GetImageFileAsync(
        Guid issueId,
        Guid imageId,
        CancellationToken cancellationToken = default);

    Task<IssueFileReferenceRow?> GetResolutionAttachmentFileAsync(
        Guid issueId,
        Guid attemptId,
        Guid attachmentId,
        CancellationToken cancellationToken = default);

    Task<List<IssueReportRow>> GetIssueReportRowsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);

    Task<List<ResolutionAttemptReportRow>> GetResolutionAttemptReportRowsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default);
}
