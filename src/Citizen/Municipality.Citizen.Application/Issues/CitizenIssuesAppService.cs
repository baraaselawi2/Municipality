using System;
using System.IO;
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
    private readonly IIssueQueryStore _issueQueryStore;
    private readonly IMunicipalityBoundaryService _boundaryService;
    private readonly FileAcceptor _fileAcceptor;
    private readonly IFileStorage _fileStorage;
    private readonly IGuidGenerator _guidGenerator;

    public CitizenIssuesAppService(
        IssueManager issueManager,
        IIssueQueryStore issueQueryStore,
        IMunicipalityBoundaryService boundaryService,
        FileAcceptor fileAcceptor,
        IFileStorage fileStorage,
        IGuidGenerator guidGenerator)
    {
        _issueManager = issueManager;
        _issueQueryStore = issueQueryStore;
        _boundaryService = boundaryService;
        _fileAcceptor = fileAcceptor;
        _fileStorage = fileStorage;
        _guidGenerator = guidGenerator;
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<PagedResultDto<CitizenIssueDto>> GetListAsync(GetMyIssuesInput input)
    {
        var filter = new IssueListFilter(CitizenId: CurrentUserId(), Status: input.Status);

        var totalCount = await _issueQueryStore.GetCountAsync(filter);
        var rows = await _issueQueryStore.GetListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<CitizenIssueDto>(totalCount, CitizenIssueDtoMapper.MapList(rows));
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<CitizenIssueDetailsDto> GetAsync(Guid id)
    {
        var detail = await _issueQueryStore.GetDetailAsync(id)
                     ?? throw MunicipalityExceptions.NotFound();

        EnsureOwned(detail.Issue);

        return CitizenIssueDtoMapper.MapDetails(detail);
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
            await _issueManager.CreateIssueAsync(
                issueId,
                CurrentUserId(),
                municipalityId,
                input.CategoryId,
                input.SubCategoryId,
                new Location(input.Latitude, input.Longitude, input.Address),
                input.Description,
                images);
        }
        catch
        {
            /* Blobs sit outside the database transaction; a rejected report must not leak them. */
            await _fileAcceptor.DeleteAsync(images);
            throw;
        }

        var row = await _issueQueryStore.GetListRowAsync(issueId)
                  ?? throw MunicipalityExceptions.NotFound();

        return CitizenIssueDtoMapper.Map(row);
    }

    [Authorize(MunicipalityCitizenPermissions.Issues.View)]
    public async Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId)
    {
        var file = await _issueQueryStore.GetImageFileAsync(issueId, imageId)
                   ?? throw MunicipalityExceptions.NotFound();

        if (file.IssueCitizenId != CurrentUserId())
        {
            throw MunicipalityExceptions.NotFound();
        }

        var stored = await _fileStorage.OpenAsync(MunicipalityFileContainers.Default, file.StorageKey)
                     ?? throw MunicipalityExceptions.NotFound();

        using var buffer = new MemoryStream();

        await using (stored.Content)
        {
            await stored.Content.CopyToAsync(buffer);
        }

        return new FileContentDto
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            Content = buffer.ToArray()
        };
    }

    private Guid CurrentUserId()
    {
        return CurrentUser.Id!.Value;
    }

    /// <summary>
    /// Ownership of a read model is checked the same way ownership of the aggregate was: the owner id
    /// on the row comes from the same column the workflow compares, and a mismatch is a 404.
    /// </summary>
    private void EnsureOwned(IssueListRow row)
    {
        if (row.CitizenId != CurrentUserId())
        {
            throw MunicipalityExceptions.NotFound();
        }
    }
}
