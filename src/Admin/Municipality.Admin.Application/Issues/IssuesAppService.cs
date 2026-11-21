using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Files;
using Municipality.Issues;
using Municipality.Teams;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Issues;

/* Only the leaf permissions appear in the grant matrix, so each method names its own leaf instead
 * of relying on a class-level group permission nobody is granted. */
public class IssuesAppService : MunicipalityAdminAppService, IIssuesAppService
{
    private readonly IssueManager _issueManager;
    private readonly IIssueRepository _issueRepository;
    private readonly ICurrentUserScope _currentUserScope;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly FileAcceptor _fileAcceptor;
    private readonly IFileStorage _fileStorage;
    private readonly IssueDtoMapper _dtoMapper;

    public IssuesAppService(
        IssueManager issueManager,
        IIssueRepository issueRepository,
        ICurrentUserScope currentUserScope,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        FileAcceptor fileAcceptor,
        IFileStorage fileStorage,
        IssueDtoMapper dtoMapper)
    {
        _issueManager = issueManager;
        _issueRepository = issueRepository;
        _currentUserScope = currentUserScope;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _fileAcceptor = fileAcceptor;
        _fileStorage = fileStorage;
        _dtoMapper = dtoMapper;
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<PagedResultDto<IssueDto>> GetListAsync(GetIssuesInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        /* The order the requirements fix (priority first, then newest) lives in the repository;
         * free-form sorting would let a caller reorder across their scope boundary. */
        var filter = new IssueListFilter(
            ScopedMunicipalityIds: scope.IsGlobal || scope.IsTeamScoped ? null : scope.MunicipalityIds,
            ScopedTeamIds: scope.IsTeamScoped ? scope.TeamIds : null,
            Status: input.Status,
            Priority: input.Priority,
            CategoryId: input.CategoryId,
            SubCategoryId: input.SubCategoryId,
            TeamId: input.TeamId,
            MunicipalityId: input.MunicipalityId,
            Keyword: input.Keyword,
            CreatedFrom: input.CreatedFrom,
            CreatedTo: input.CreatedTo);

        var totalCount = await _issueRepository.GetCountAsync(filter);
        var issues = await _issueRepository.GetPagedListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<IssueDto>(totalCount, await _dtoMapper.MapListAsync(issues));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<IssueDetailsDto> GetAsync(Guid id)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetVisibleIssueAsync(id, scope, withDetails: true);

        return await _dtoMapper.MapDetailsAsync(issue);
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<PagedResultDto<IssueDto>> GetPendingResolutionsAsync(GetPendingResolutionsInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        var filter = new IssueListFilter(
            ScopedMunicipalityIds: scope.IsGlobal || scope.IsTeamScoped ? null : scope.MunicipalityIds,
            ScopedTeamIds: scope.IsTeamScoped ? scope.TeamIds : null,
            MunicipalityId: input.MunicipalityId)
        {
            HasOpenResolutionAttempt = true
        };

        var totalCount = await _issueRepository.GetCountAsync(filter);
        var issues = await _issueRepository.GetPagedListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<IssueDto>(totalCount, await _dtoMapper.MapListAsync(issues));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.SetPriority)]
    public async Task<IssueDto> SetPriorityAsync(Guid id, SetIssuePriorityDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await GetVisibleIssueAsync(id, scope);

        return await _dtoMapper.MapAsync(await _issueManager.SetPriorityAsync(
            id,
            input.Priority,
            CurrentUserId()));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.AssignTeam)]
    public async Task<IssueDto> AssignTeamAsync(AssignIssueTeamDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await GetVisibleIssueAsync(input.IssueId, scope);
        await _currentUserScope.EnsureTeamInScopeAsync(input.TeamId);

        return await _dtoMapper.MapAsync(await _issueManager.AssignTeamAsync(
            input.IssueId,
            input.TeamId,
            isReassignment: false,
            CurrentUserId()));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.AssignTeam)]
    public async Task<IssueDto> ReassignTeamAsync(ReassignIssueTeamDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await GetVisibleIssueAsync(input.IssueId, scope);
        await _currentUserScope.EnsureTeamInScopeAsync(input.TeamId);

        return await _dtoMapper.MapAsync(await _issueManager.AssignTeamAsync(
            input.IssueId,
            input.TeamId,
            isReassignment: true,
            CurrentUserId()));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.SubmitResolution)]
    [RemoteService(IsEnabled = false)]
    public async Task<IssueDto> SubmitResolutionAsync(SubmitResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetVisibleIssueAsync(input.IssueId, scope);

        await EnsureTeamSupervisorAsync(issue.CurrentTeamId);

        var saved = await _fileAcceptor.AcceptAsync(
            issue.Id,
            "resolutions",
            input.Files,
            IssueConsts.MaxResolutionAttachmentCount);

        try
        {
            return await _dtoMapper.MapAsync(await _issueManager.SubmitResolutionAsync(
                issue.Id,
                CurrentUserId(),
                input.Description,
                saved));
        }
        catch
        {
            /* Blobs sit outside the database transaction; a rejected state change must not leak them. */
            await _fileAcceptor.DeleteAsync(saved);
            throw;
        }
    }

    [Authorize(MunicipalityAdminPermissions.Issues.Verify)]
    public async Task<IssueDto> ApproveResolutionAsync(ApproveResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await GetVisibleIssueAsync(input.IssueId, scope);

        return await _dtoMapper.MapAsync(await _issueManager.ApproveResolutionAsync(
            input.IssueId,
            input.AttemptId,
            CurrentUserId()));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.RejectResolution)]
    public async Task<IssueDto> RejectResolutionAsync(RejectResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await GetVisibleIssueAsync(input.IssueId, scope);

        return await _dtoMapper.MapAsync(await _issueManager.RejectResolutionAsync(
            input.IssueId,
            input.AttemptId,
            input.Reason,
            CurrentUserId()));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.MarkWorkReady)]
    public async Task MarkWorkReadyAsync(MarkWorkReadyDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetVisibleIssueAsync(input.IssueId, scope);

        /* Who may raise it is checked here; what the workflow does with it belongs to the manager. */
        await EnsureTeamEmployeeAsync(issue.CurrentTeamId);

        await _issueManager.MarkWorkReadyAsync(issue.Id, CurrentUserId());
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetVisibleIssueAsync(issueId, scope, withDetails: true);

        var image = issue.Images.FirstOrDefault(x => x.Id == imageId)
                    ?? throw MunicipalityExceptions.NotFound();

        return await ReadAsync(image.StorageKey, image.FileName, image.ContentType);
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<FileContentDto> GetResolutionAttachmentAsync(
        Guid issueId,
        Guid attemptId,
        Guid attachmentId)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetVisibleIssueAsync(issueId, scope, withDetails: true);

        var attempt = issue.ResolutionAttempts.FirstOrDefault(x => x.Id == attemptId)
                      ?? throw MunicipalityExceptions.NotFound();

        var attachment = attempt.Attachments.FirstOrDefault(x => x.Id == attachmentId)
                         ?? throw MunicipalityExceptions.NotFound();

        return await ReadAsync(attachment.StorageKey, attachment.FileName, attachment.ContentType);
    }

    private Guid CurrentUserId()
    {
        return CurrentUser.Id!.Value;
    }

    /// <summary>
    /// Triage and verification belong to the branch that owns the issue. A supervisor or employee
    /// reaches their own team's work through the team-side operations, never through these.
    /// </summary>
    private static void EnsureBranchLevel(UserScope scope)
    {
        if (!scope.IsGlobal && scope.IsTeamScoped)
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    private async Task<Issue> GetVisibleIssueAsync(
        Guid id,
        UserScope scope,
        bool withDetails = false)
    {
        var issue = withDetails
            ? await _issueRepository.FindWithDetailsAsync(id)
            : await _issueRepository.FindAsync(id);

        if (issue == null || !IsVisible(issue, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        return issue;
    }

    private static bool IsVisible(Issue issue, UserScope scope)
    {
        if (scope.IsGlobal)
        {
            return true;
        }

        return scope.IsTeamScoped
            ? issue.CurrentTeamId.HasValue && scope.TeamIds.Contains(issue.CurrentTeamId.Value)
            : scope.MunicipalityIds.Contains(issue.MunicipalityId);
    }

    private async Task EnsureTeamEmployeeAsync(Guid? teamId)
    {
        if (teamId == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        var assignment = await _employeeTeamAssignmentRepository
            .FindCurrentByEmployeeIdAsync(CurrentUserId());

        if (assignment == null || assignment.TeamId != teamId.Value)
        {
            throw new UserFriendlyException(
                "The employee does not currently belong to this team.",
                MunicipalityDomainErrorCodes.EmployeeNotInTeam);
        }
    }

    private async Task EnsureTeamSupervisorAsync(Guid? teamId)
    {
        if (teamId == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        var assignment = await _supervisorTeamAssignmentRepository.FindCurrentByTeamIdAsync(teamId.Value);
        var userId = CurrentUserId();

        if (assignment == null || assignment.SupervisorId != userId)
        {
            throw new UserFriendlyException(
                "The supervisor is not assigned to this team.",
                MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);
        }
    }

    private async Task<FileContentDto> ReadAsync(string storageKey, string fileName, string contentType)
    {
        var stored = await _fileStorage.OpenAsync(MunicipalityFileContainers.Default, storageKey)
                     ?? throw MunicipalityExceptions.NotFound();

        using var buffer = new MemoryStream();

        await using (stored.Content)
        {
            await stored.Content.CopyToAsync(buffer);
        }

        return new FileContentDto
        {
            FileName = fileName,
            ContentType = contentType,
            Content = buffer.ToArray()
        };
    }
}
