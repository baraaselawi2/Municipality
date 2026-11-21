using System.Collections.Generic;
using System.Linq;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

/// <summary>
/// The citizen's read model: the outcome and the timeline, never the internal workflow labels. The
/// names and the approved resolution text already sit on the row, so this shaping runs no query, and
/// a list, a detail and the reply to a new report all come from the same methods.
/// </summary>
public static class CitizenIssueDtoMapper
{
    public static List<CitizenIssueDto> MapList(IReadOnlyList<IssueListRow> rows)
    {
        return rows.Select(Map).ToList();
    }

    public static CitizenIssueDto Map(IssueListRow row)
    {
        return new CitizenIssueDto
        {
            Id = row.Id,
            TrackingNumber = row.TrackingNumber,
            CategoryId = row.CategoryId,
            CategoryName = row.CategoryName,
            SubCategoryId = row.SubCategoryId,
            SubCategoryName = row.SubCategoryName,
            Latitude = row.Latitude,
            Longitude = row.Longitude,
            Address = row.Address,
            Description = row.Description,
            Status = row.Status,
            CreationTime = row.CreationTime,
            CompletedAt = row.CompletedAt,
            Images = row.Images
                .Select(image => new CitizenIssueImageDto
                {
                    Id = image.Id,
                    FileName = image.FileName,
                    ContentType = image.ContentType,
                    FileSize = image.FileSize
                })
                .ToList(),
            ResolutionSummary = row.ApprovedResolutionDescription
        };
    }

    public static CitizenIssueDetailsDto MapDetails(IssueDetailRow detail)
    {
        var dto = Map(detail.Issue);

        return new CitizenIssueDetailsDto
        {
            Id = dto.Id,
            TrackingNumber = dto.TrackingNumber,
            CategoryId = dto.CategoryId,
            CategoryName = dto.CategoryName,
            SubCategoryId = dto.SubCategoryId,
            SubCategoryName = dto.SubCategoryName,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Address = dto.Address,
            Description = dto.Description,
            Status = dto.Status,
            CreationTime = dto.CreationTime,
            CompletedAt = dto.CompletedAt,
            Images = dto.Images,
            ResolutionSummary = dto.ResolutionSummary,
            Timeline = detail.StatusHistory
                .Select(x => new CitizenIssueStatusEventDto
                {
                    Status = x.ToStatus,
                    ChangedAt = x.ChangedAt
                })
                .ToList()
        };
    }
}
