using System.Collections.Generic;
using System.Linq;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

/// <summary>
/// Read rows in, DTOs out. The classification names and the images arrive on the row, so nothing here
/// queries a table, and the same methods shape a paged list, a detail and the response of a mutation —
/// which is why those three cannot report the same issue differently.
/// </summary>
public static class IssueDtoMapper
{
    public static List<IssueDto> MapList(IReadOnlyList<IssueListRow> rows)
    {
        return rows.Select(Map).ToList();
    }

    public static IssueDto Map(IssueListRow row)
    {
        return new IssueDto
        {
            Id = row.Id,
            TrackingNumber = row.TrackingNumber,
            CitizenId = row.CitizenId,
            MunicipalityId = row.MunicipalityId,
            CurrentTeamId = row.CurrentTeamId,
            CategoryId = row.CategoryId,
            CategoryName = row.CategoryName,
            SubCategoryId = row.SubCategoryId,
            SubCategoryName = row.SubCategoryName,
            Latitude = row.Latitude,
            Longitude = row.Longitude,
            Address = row.Address,
            Description = row.Description,
            Priority = row.Priority,
            Status = row.Status,
            CompletedAt = row.CompletedAt,
            CreationTime = row.CreationTime,
            Images = row.Images.Select(Map).ToList(),
            OpenResolutionAttemptId = row.OpenResolutionAttemptId
        };
    }

    public static IssueDetailsDto MapDetails(IssueDetailRow detail)
    {
        var dto = Map(detail.Issue);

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
            Description = dto.Description,
            Priority = dto.Priority,
            Status = dto.Status,
            CompletedAt = dto.CompletedAt,
            CreationTime = dto.CreationTime,
            Images = dto.Images,
            OpenResolutionAttemptId = dto.OpenResolutionAttemptId,
            ResolutionAttempts = detail.ResolutionAttempts.Select(Map).ToList(),
            TeamAssignments = detail.TeamAssignments.Select(Map).ToList(),
            StatusHistory = detail.StatusHistory.Select(Map).ToList(),
            PriorityHistory = detail.PriorityHistory.Select(Map).ToList()
        };
    }

    private static IssueImageDto Map(IssueImageRow image)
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

    private static ResolutionAttemptDto Map(ResolutionAttemptRow attempt)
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

    private static ResolutionAttachmentDto Map(ResolutionAttachmentRow attachment)
    {
        return new ResolutionAttachmentDto
        {
            Id = attachment.Id,
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            FileSize = attachment.FileSize
        };
    }

    private static IssueTeamAssignmentDto Map(IssueTeamAssignmentRow assignment)
    {
        return new IssueTeamAssignmentDto
        {
            TeamId = assignment.TeamId,
            AssignedAt = assignment.AssignedAt,
            EndedAt = assignment.EndedAt,
            AssignedBy = assignment.AssignedBy
        };
    }

    private static IssueStatusHistoryDto Map(IssueStatusEventRow history)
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

    private static IssuePriorityHistoryDto Map(IssuePriorityEventRow history)
    {
        return new IssuePriorityHistoryDto
        {
            FromPriority = history.FromPriority,
            ToPriority = history.ToPriority,
            ChangedAt = history.ChangedAt,
            ChangedBy = history.ChangedBy
        };
    }
}
