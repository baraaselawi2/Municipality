using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Categories;
using Municipality.Issues;
using Volo.Abp.DependencyInjection;

namespace Municipality.Admin.Issues;

/// <summary>
/// The issue aggregate in, the read model out. Classification names are looked up for the ids the
/// requested issues actually reference rather than loading the whole category table on every call.
/// </summary>
public class IssueDtoMapper : ITransientDependency
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISubCategoryRepository _subCategoryRepository;

    public IssueDtoMapper(
        ICategoryRepository categoryRepository,
        ISubCategoryRepository subCategoryRepository)
    {
        _categoryRepository = categoryRepository;
        _subCategoryRepository = subCategoryRepository;
    }

    public async Task<List<IssueDto>> MapListAsync(IReadOnlyList<Issue> issues)
    {
        var names = await GetNamesAsync(issues);

        return issues.Select(issue => Map(issue, names)).ToList();
    }

    public async Task<IssueDto> MapAsync(Issue issue)
    {
        return Map(issue, await GetNamesAsync(new List<Issue> { issue }));
    }

    public async Task<IssueDetailsDto> MapDetailsAsync(Issue issue)
    {
        var dto = Map(issue, await GetNamesAsync(new List<Issue> { issue }));

        return new IssueDetailsDto
        {
            Id = dto.Id,
            TrackingNumber = dto.TrackingNumber,
            CitizenId = dto.CitizenId,
            MunicipalityId = dto.MunicipalityId,
            CurrentTeamId = dto.CurrentTeamId,
            CategoryId = dto.CategoryId,
            CategoryName = dto.CategoryName,
            SubCategoryId = dto.SubCategoryId,
            SubCategoryName = dto.SubCategoryName,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Address = dto.Address,
            Priority = dto.Priority,
            Status = dto.Status,
            CompletedAt = dto.CompletedAt,
            CreationTime = dto.CreationTime,
            Images = dto.Images,
            OpenResolutionAttemptId = dto.OpenResolutionAttemptId,
            ResolutionAttempts = issue.ResolutionAttempts
                .OrderByDescending(x => x.SubmittedAt)
                .Select(Map)
                .ToList(),
            TeamAssignments = issue.TeamAssignments
                .OrderBy(x => x.AssignedAt)
                .Select(Map)
                .ToList(),
            StatusHistory = issue.StatusHistory
                .OrderBy(x => x.ChangedAt)
                .Select(Map)
                .ToList(),
            PriorityHistory = issue.PriorityHistory
                .OrderBy(x => x.ChangedAt)
                .Select(Map)
                .ToList()
        };
    }

    private async Task<NameLookup> GetNamesAsync(IReadOnlyList<Issue> issues)
    {
        if (issues.Count == 0)
        {
            return NameLookup.Empty;
        }

        var categoryIds = issues.Select(x => x.CategoryId).Distinct().ToList();
        var subCategoryIds = issues.Select(x => x.SubCategoryId).Distinct().ToList();

        return new NameLookup(
            (await _categoryRepository.GetListAsync(x => categoryIds.Contains(x.Id)))
                .ToDictionary(x => x.Id, x => x.Name),
            (await _subCategoryRepository.GetListAsync(x => subCategoryIds.Contains(x.Id)))
                .ToDictionary(x => x.Id, x => x.Name));
    }

    private static IssueDto Map(Issue issue, NameLookup names)
    {
        return new IssueDto
        {
            Id = issue.Id,
            TrackingNumber = issue.TrackingNumber,
            CitizenId = issue.CitizenId,
            MunicipalityId = issue.MunicipalityId,
            CurrentTeamId = issue.CurrentTeamId,
            CategoryId = issue.CategoryId,
            CategoryName = names.CategoryNames.GetValueOrDefault(issue.CategoryId),
            SubCategoryId = issue.SubCategoryId,
            SubCategoryName = names.SubCategoryNames.GetValueOrDefault(issue.SubCategoryId),
            Latitude = issue.Location.Latitude,
            Longitude = issue.Location.Longitude,
            Address = issue.Location.Address,
            Priority = issue.Priority,
            Status = issue.Status,
            CompletedAt = issue.CompletedAt,
            CreationTime = issue.CreationTime,
            Images = issue.Images.Select(Map).ToList(),
            OpenResolutionAttemptId = issue.OpenResolutionAttempt?.Id
        };
    }

    private static IssueImageDto Map(IssueImage image)
    {
        return new IssueImageDto
        {
            Id = image.Id,
            FileName = image.FileName,
            ContentType = image.ContentType,
            FileSize = image.FileSize,
            CreationTime = image.CreationTime
        };
    }

    private static ResolutionAttemptDto Map(ResolutionAttempt attempt)
    {
        return new ResolutionAttemptDto
        {
            Id = attempt.Id,
            SubmittedBySupervisorId = attempt.SubmittedBySupervisorId,
            Description = attempt.Description,
            Status = attempt.Status,
            SubmittedAt = attempt.SubmittedAt,
            VerifiedAt = attempt.VerifiedAt,
            RejectionReason = attempt.RejectionReason,
            Attachments = attempt.Attachments.Select(Map).ToList()
        };
    }

    private static ResolutionAttachmentDto Map(ResolutionAttachment attachment)
    {
        return new ResolutionAttachmentDto
        {
            Id = attachment.Id,
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            FileSize = attachment.FileSize
        };
    }

    private static IssueTeamAssignmentDto Map(IssueTeamAssignment assignment)
    {
        return new IssueTeamAssignmentDto
        {
            TeamId = assignment.TeamId,
            AssignedAt = assignment.AssignedAt,
            EndedAt = assignment.EndedAt,
            AssignedBy = assignment.AssignedBy
        };
    }

    private static IssueStatusHistoryDto Map(IssueStatusHistory history)
    {
        return new IssueStatusHistoryDto
        {
            FromStatus = history.FromStatus,
            ToStatus = history.ToStatus,
            ChangedAt = history.ChangedAt,
            ChangedBy = history.ChangedBy,
            Reason = history.Reason
        };
    }

    private static IssuePriorityHistoryDto Map(IssuePriorityHistory history)
    {
        return new IssuePriorityHistoryDto
        {
            FromPriority = history.FromPriority,
            ToPriority = history.ToPriority,
            ChangedAt = history.ChangedAt,
            ChangedBy = history.ChangedBy
        };
    }

    private sealed record NameLookup(
        IReadOnlyDictionary<Guid, string> CategoryNames,
        IReadOnlyDictionary<Guid, string> SubCategoryNames)
    {
        public static readonly NameLookup Empty =
            new(new Dictionary<Guid, string>(), new Dictionary<Guid, string>());
    }
}
