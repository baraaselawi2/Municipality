using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Categories;
using Municipality.Issues;
using Volo.Abp.DependencyInjection;

namespace Municipality.Citizen.Issues;

/// <summary>
/// The citizen's read model: the outcome and the timeline, never the internal workflow labels.
/// Classification names are fetched for the ids in the page, not for the whole table.
/// </summary>
public class CitizenIssueDtoMapper : ITransientDependency
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISubCategoryRepository _subCategoryRepository;

    public CitizenIssueDtoMapper(
        ICategoryRepository categoryRepository,
        ISubCategoryRepository subCategoryRepository)
    {
        _categoryRepository = categoryRepository;
        _subCategoryRepository = subCategoryRepository;
    }

    public async Task<List<CitizenIssueDto>> MapListAsync(IReadOnlyList<Issue> issues)
    {
        var names = await GetNamesAsync(issues);

        return issues.Select(issue => Map(issue, names)).ToList();
    }

    public async Task<CitizenIssueDto> MapAsync(Issue issue)
    {
        return Map(issue, await GetNamesAsync(new List<Issue> { issue }));
    }

    public async Task<CitizenIssueDetailsDto> MapDetailsAsync(Issue issue)
    {
        var dto = Map(issue, await GetNamesAsync(new List<Issue> { issue }));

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
            Status = dto.Status,
            CreationTime = dto.CreationTime,
            CompletedAt = dto.CompletedAt,
            Images = dto.Images,
            ResolutionSummary = dto.ResolutionSummary,
            Timeline = issue.StatusHistory
                .OrderBy(x => x.ChangedAt)
                .Select(x => new CitizenIssueStatusEventDto
                {
                    Status = x.ToStatus,
                    ChangedAt = x.ChangedAt
                })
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

    private static CitizenIssueDto Map(Issue issue, NameLookup names)
    {
        /* The approved attempt is the answer the citizen receives; a rejected one is not an outcome. */
        var approved = issue.ResolutionAttempts
            .Where(x => x.Status == ResolutionAttemptStatus.Approved)
            .OrderByDescending(x => x.VerifiedAt)
            .FirstOrDefault();

        return new CitizenIssueDto
        {
            Id = issue.Id,
            TrackingNumber = issue.TrackingNumber,
            CategoryId = issue.CategoryId,
            CategoryName = names.CategoryNames.GetValueOrDefault(issue.CategoryId),
            SubCategoryId = issue.SubCategoryId,
            SubCategoryName = names.SubCategoryNames.GetValueOrDefault(issue.SubCategoryId),
            Latitude = issue.Location.Latitude,
            Longitude = issue.Location.Longitude,
            Address = issue.Location.Address,
            Status = issue.Status,
            CreationTime = issue.CreationTime,
            CompletedAt = issue.CompletedAt,
            Images = issue.Images
                .Select(image => new CitizenIssueImageDto
                {
                    Id = image.Id,
                    FileName = image.FileName,
                    ContentType = image.ContentType,
                    FileSize = image.FileSize
                })
                .ToList(),
            ResolutionSummary = approved?.Description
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
