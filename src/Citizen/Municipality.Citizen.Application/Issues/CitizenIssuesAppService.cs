using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Citizen.Permissions;
using Municipality.Files;
using Municipality.Issues;
using Municipality.Organizations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Guids;

namespace Municipality.Citizen.Issues;

/// <summary>
/// A citizen sees exactly their own reports. There is no scope to resolve: the owner id comes from
/// the authenticated user and is applied to every read and write, so another citizen's issue
/// answers 404 rather than 403.
/// </summary>
public class CitizenIssuesAppService : MunicipalityCitizenAppService, ICitizenIssuesAppService
{
    private readonly IssueManager _issueManager;
    private readonly IIssueRepository _issueRepository;
    private readonly IMunicipalityBoundaryService _boundaryService;
    private readonly FileAcceptor _fileAcceptor;
    private readonly IFileStorage _fileStorage;
    private readonly IGuidGenerator _guidGenerator;
    private readonly CitizenIssueDtoMapper _dtoMapper;

    public CitizenIssuesAppService(
        IssueManager issueManager,
        IIssueRepository issueRepository,
        IMunicipalityBoundaryService boundaryService,
        FileAcceptor fileAcceptor,
        IFileStorage fileStorage,
        IGuidGenerator guidGenerator,
        CitizenIssueDtoMapper dtoMapper)
    {
        _issueManager = issueManager;
        _issueRepository = issueRepository;
        _boundaryService = boundaryService;
        _fileAcceptor = fileAcceptor;
        _fileStorage = fileStorage;
        _guidGenerator = guidGenerator;
        _dtoMapper = dtoMapper;
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<PagedResultDto<CitizenIssueDto>> GetListAsync(GetMyIssuesInput input)
    {
        var filter = new IssueListFilter(CitizenId: CurrentUserId(), Status: input.Status);

        var totalCount = await _issueRepository.GetCountAsync(filter);
        var issues = await _issueRepository.GetPagedListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<CitizenIssueDto>(totalCount, await _dtoMapper.MapListAsync(issues));
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<CitizenIssueDetailsDto> GetAsync(Guid id)
    {
        var issue = await GetOwnedIssueAsync(id, withDetails: true);

        return await _dtoMapper.MapDetailsAsync(issue);
    }

    /// <summary>
    /// The responsible municipality is derived from the reported point, never from the request: a
    /// citizen cannot choose which branch handles their report.
    /// </summary>
    [Authorize(MunicipalityCitizenPermissions.Issues.Create)]
    [RemoteService(IsEnabled = false)]
    public async Task<CitizenIssueDto> CreateAsync(CreateIssueDto input)
    {
        var issueId = _guidGenerator.Create();

        var municipalityId = await _boundaryService.FindMunicipalityIdAtAsync(
                             input.Latitude,
                             input.Longitude)
                             ?? throw new UserFriendlyException(
                                 "The reported location is outside every municipality.",
                                 MunicipalityDomainErrorCodes.LocationOutsideAnyMunicipality);

        var images = await _fileAcceptor.AcceptAsync(
            issueId,
            "images",
            input.Images,
            IssueConsts.MaxImageCount);

        try
        {
            var issue = await _issueManager.CreateIssueAsync(
                issueId,
                CurrentUserId(),
                municipalityId,
                input.CategoryId,
                input.SubCategoryId,
                new Location(input.Latitude, input.Longitude, input.Address),
                images);

            return await _dtoMapper.MapAsync(issue);
        }
        catch
        {
            /* Blobs sit outside the database transaction; a rejected report must not leak them. */
            await _fileAcceptor.DeleteAsync(images);
            throw;
        }
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId)
    {
        var issue = await GetOwnedIssueAsync(issueId, withDetails: true);

        var image = issue.Images.FirstOrDefault(x => x.Id == imageId)
                    ?? throw MunicipalityExceptions.NotFound();

        var stored = await _fileStorage.OpenAsync(MunicipalityFileContainers.Default, image.StorageKey)
                     ?? throw MunicipalityExceptions.NotFound();

        using var buffer = new MemoryStream();

        await using (stored.Content)
        {
            await stored.Content.CopyToAsync(buffer);
        }

        return new FileContentDto
        {
            FileName = image.FileName,
            ContentType = image.ContentType,
            Content = buffer.ToArray()
        };
    }

    private Guid CurrentUserId()
    {
        return CurrentUser.Id!.Value;
    }

    private async Task<Issue> GetOwnedIssueAsync(Guid id, bool withDetails)
    {
        var issue = withDetails
            ? await _issueRepository.FindWithDetailsAsync(id)
            : await _issueRepository.FindAsync(id);

        if (issue == null || issue.CitizenId != CurrentUserId())
        {
            throw MunicipalityExceptions.NotFound();
        }

        return issue;
    }
}
