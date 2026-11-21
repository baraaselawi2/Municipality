using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Issues;
using Volo.Abp.Uow;

namespace Municipality.EntityFrameworkCore.Issues;

/// <summary>
/// The projection side of the issue table. Every method names the columns its endpoint answers with
/// and nothing else, so no read here pays for a workflow history it never returns.
///
/// The list projection is the single definition of what an issue row looks like on the way out; the
/// detail read reuses it and adds the child collections, which is why a detail cannot drift away from
/// the list entry above it. Filtering and order go through <see cref="IssueQueryFilter"/>, shared by
/// the count, page and report reads of this store, so a total is never computed over another set than
/// the page above it.
///
/// The unit-of-work marker is what the repository used to bring along: a caller outside a request's
/// unit of work still gets a DbContext.
/// </summary>
public class EfCoreIssueQueryStore : IIssueQueryStore, ITransientDependency, IUnitOfWorkEnabled
{
    private readonly IDbContextProvider<MunicipalityDbContext> _dbContextProvider;

    public EfCoreIssueQueryStore(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<long> GetCountAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await IssueQueryFilter.Apply(db.Issues.AsNoTracking(), filter)
            .LongCountAsync(cancellationToken);
    }

    public async Task<List<IssueListRow>> GetListAsync(
        IssueListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await IssueQueryFilter.ApplyDefaultOrder(
                IssueQueryFilter.Apply(db.Issues.AsNoTracking(), filter))
            .Select(ListRowProjection(db))
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public async Task<IssueListRow?> GetListRowAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Issues
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ListRowProjection(db))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IssueDetailRow?> GetDetailAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* The parent comes from the list projection, so a detail cannot drift from the list row above
         * it; the children are the only part read here that no list asks for. */
        var children = await db.Issues
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(DetailChildrenProjection())
            .FirstOrDefaultAsync(cancellationToken);

        if (children == null)
        {
            return null;
        }

        var row = await GetListRowAsync(id, cancellationToken);

        return row == null ? null : children with { Issue = row };
    }

    public async Task<List<IssueTrackingNumberRow>> GetTrackingNumberRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* Two columns, on the clustered key: the caller has the ids and wants only the reference each
         * issue is known by, which is not a reason to materialise the aggregate. */
        return await db.Issues
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new IssueTrackingNumberRow
            {
                Id = x.Id,
                TrackingNumber = x.TrackingNumber
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IssueFileReferenceRow?> GetImageFileAsync(
        Guid issueId,
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* Reached from the issue because the child rows carry no inverse navigation, and because the
         * caller's visibility check needs the parent's three scope columns. */
        return await db.Issues
            .AsNoTracking()
            .Where(x => x.Id == issueId)
            .SelectMany(x => x.Images
                .Where(image => image.Id == imageId)
                .Select(image => new IssueFileReferenceRow
                {
                    Id = image.Id,
                    StorageKey = image.StorageKey,
                    FileName = image.FileName,
                    ContentType = image.ContentType,
                    FileSize = image.FileSize,
                    IssueCitizenId = x.CitizenId,
                    IssueMunicipalityId = x.MunicipalityId,
                    IssueCurrentTeamId = x.CurrentTeamId
                }))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IssueFileReferenceRow?> GetResolutionAttachmentFileAsync(
        Guid issueId,
        Guid attemptId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await db.Issues
            .AsNoTracking()
            .Where(x => x.Id == issueId)
            .SelectMany(x => x.ResolutionAttempts
                .Where(attempt => attempt.Id == attemptId)
                .SelectMany(attempt => attempt.Attachments
                    .Where(attachment => attachment.Id == attachmentId)
                    .Select(attachment => new IssueFileReferenceRow
                    {
                        Id = attachment.Id,
                        StorageKey = attachment.StorageKey,
                        FileName = attachment.FileName,
                        ContentType = attachment.ContentType,
                        FileSize = attachment.FileSize,
                        IssueCitizenId = x.CitizenId,
                        IssueMunicipalityId = x.MunicipalityId,
                        IssueCurrentTeamId = x.CurrentTeamId
                    })))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<IssueReportRow>> GetIssueReportRowsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        /* Reports tally over a whole scope, so this reads the grouped columns only: an aggregate here
         * would bring the descriptions, the histories and the files of every issue in the range. */
        return await IssueQueryFilter.Apply(db.Issues.AsNoTracking(), filter)
            .Select(x => new IssueReportRow
            {
                Status = x.Status,
                Priority = x.Priority,
                CategoryId = x.CategoryId,
                CurrentTeamId = x.CurrentTeamId,
                MunicipalityId = x.MunicipalityId,
                CreationTime = x.CreationTime,
                CompletedAt = x.CompletedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ResolutionAttemptReportRow>> GetResolutionAttemptReportRowsAsync(
        IssueListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();

        return await IssueQueryFilter.Apply(db.Issues.AsNoTracking(), filter)
            .SelectMany(x => x.ResolutionAttempts.Select(attempt => new ResolutionAttemptReportRow
            {
                Status = attempt.Status,
                SubmittedAt = attempt.SubmittedAt,
                VerifiedAt = attempt.VerifiedAt
            }))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The one projection of an issue's own columns. Reached through the store, never through the
    /// aggregate, so a list can carry the classification names without loading either table whole.
    /// </summary>
    private static Expression<Func<Issue, IssueListRow>> ListRowProjection(MunicipalityDbContext db)
    {
        return x => new IssueListRow
        {
            Id = x.Id,
            TrackingNumber = x.TrackingNumber,
            CitizenId = x.CitizenId,
            MunicipalityId = x.MunicipalityId,
            CurrentTeamId = x.CurrentTeamId,
            CategoryId = x.CategoryId,
            CategoryName = db.Categories
                .Where(category => category.Id == x.CategoryId)
                .Select(category => category.Name)
                .FirstOrDefault(),
            SubCategoryId = x.SubCategoryId,
            SubCategoryName = db.SubCategories
                .Where(subCategory => subCategory.Id == x.SubCategoryId)
                .Select(subCategory => subCategory.Name)
                .FirstOrDefault(),
            Latitude = x.Location.Latitude,
            Longitude = x.Location.Longitude,
            Address = x.Location.Address,
            Description = x.Description,
            Priority = x.Priority,
            Status = x.Status,
            CompletedAt = x.CompletedAt,
            CreationTime = x.CreationTime,
            Images = x.Images
                .OrderBy(image => image.CreationTime)
                .ThenBy(image => image.Id)
                .Select(image => new IssueImageRow
                {
                    Id = image.Id,
                    FileName = image.FileName,
                    ContentType = image.ContentType,
                    FileSize = image.FileSize,
                    CreationTime = image.CreationTime
                })
                .ToList(),
            /* The cast is what makes "no open attempt" a null rather than Guid.Empty: the subquery
             * returns no row, and a non-nullable column read that way defaults to zero. */
            OpenResolutionAttemptId = x.ResolutionAttempts
                .Where(attempt => attempt.Status == ResolutionAttemptStatus.Submitted)
                .Select(attempt => (Guid?)attempt.Id)
                .FirstOrDefault(),
            ApprovedResolutionDescription = x.ResolutionAttempts
                .Where(attempt => attempt.Status == ResolutionAttemptStatus.Approved)
                .OrderByDescending(attempt => attempt.VerifiedAt)
                .Select(attempt => attempt.Description)
                .FirstOrDefault()
        };
    }

    /// <summary>
    /// The four workflow collections, in the order the detail screens list them. The parent stays
    /// empty here and is filled by <see cref="GetDetailAsync"/> from the shared list projection.
    /// </summary>
    private static Expression<Func<Issue, IssueDetailRow>> DetailChildrenProjection()
    {
        return x => new IssueDetailRow
        {
            ResolutionAttempts = x.ResolutionAttempts
                .OrderByDescending(attempt => attempt.SubmittedAt)
                .Select(attempt => new ResolutionAttemptRow
                {
                    Id = attempt.Id,
                    SubmittedBySupervisorId = attempt.SubmittedBySupervisorId,
                    Description = attempt.Description,
                    Status = attempt.Status,
                    SubmittedAt = attempt.SubmittedAt,
                    VerifiedAt = attempt.VerifiedAt,
                    RejectionReason = attempt.RejectionReason,
                    Attachments = attempt.Attachments
                        .Select(attachment => new ResolutionAttachmentRow
                        {
                            Id = attachment.Id,
                            FileName = attachment.FileName,
                            ContentType = attachment.ContentType,
                            FileSize = attachment.FileSize
                        })
                        .ToList()
                })
                .ToList(),
            TeamAssignments = x.TeamAssignments
                .OrderBy(assignment => assignment.AssignedAt)
                .Select(assignment => new IssueTeamAssignmentRow
                {
                    TeamId = assignment.TeamId,
                    AssignedAt = assignment.AssignedAt,
                    EndedAt = assignment.EndedAt,
                    AssignedBy = assignment.AssignedBy
                })
                .ToList(),
            StatusHistory = x.StatusHistory
                .OrderBy(history => history.ChangedAt)
                .Select(history => new IssueStatusEventRow
                {
                    FromStatus = history.FromStatus,
                    ToStatus = history.ToStatus,
                    ChangedAt = history.ChangedAt,
                    ChangedBy = history.ChangedBy,
                    Reason = history.Reason
                })
                .ToList(),
            PriorityHistory = x.PriorityHistory
                .OrderBy(history => history.ChangedAt)
                .Select(history => new IssuePriorityEventRow
                {
                    FromPriority = history.FromPriority,
                    ToPriority = history.ToPriority,
                    ChangedAt = history.ChangedAt,
                    ChangedBy = history.ChangedBy
                })
                .ToList()
        };
    }
}
