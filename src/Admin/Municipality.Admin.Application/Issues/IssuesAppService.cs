using System;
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
    private readonly IIssueQueryStore _issueQueryStore;
    private readonly ICurrentUserScope _currentUserScope;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly FileAcceptor _fileAcceptor;
    private readonly IFileStorage _fileStorage;

    public IssuesAppService(
        IssueManager issueManager,
        IIssueQueryStore issueQueryStore,
        ICurrentUserScope currentUserScope,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        FileAcceptor fileAcceptor,
        IFileStorage fileStorage)
    {
        _issueManager = issueManager;
        _issueQueryStore = issueQueryStore;
        _currentUserScope = currentUserScope;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _fileAcceptor = fileAcceptor;
        _fileStorage = fileStorage;
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<PagedResultDto<IssueDto>> GetListAsync(GetIssuesInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        /* The order the requirements fix (priority first, then newest) lives in the query filter;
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

        var totalCount = await _issueQueryStore.GetCountAsync(filter);
        var rows = await _issueQueryStore.GetListAsync(filter, input.MaxResultCount, input.SkipCount);

        return new PagedResultDto<IssueDto>(totalCount, IssueDtoMapper.MapList(rows));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<IssueDetailsDto> GetAsync(Guid id)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var detail = await _issueQueryStore.GetDetailAsync(id)
                     ?? throw MunicipalityExceptions.NotFound();

        if (!IsVisible(detail.Issue, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        return IssueDtoMapper.MapDetails(detail);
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

        var totalCount = await _issueQueryStore.GetCountAsync(filter);
        var rows = await _issueQueryStore.GetListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<IssueDto>(totalCount, IssueDtoMapper.MapList(rows));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.SetPriority)]
    public async Task<IssueDto> SetPriorityAsync(Guid id, SetIssuePriorityDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await EnsureIssueVisibleAsync(id, scope);

        await _issueManager.SetPriorityAsync(id, input.Priority, CurrentUserId());

        return IssueDtoMapper.Map(await GetIssueRowAsync(id));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.AssignTeam)]
    public async Task<IssueDto> AssignTeamAsync(AssignIssueTeamDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await EnsureIssueVisibleAsync(input.IssueId, scope);
        await _currentUserScope.EnsureTeamInScopeAsync(input.TeamId);

        await _issueManager.AssignTeamAsync(
            input.IssueId,
            input.TeamId,
            isReassignment: false,
            CurrentUserId());

        return IssueDtoMapper.Map(await GetIssueRowAsync(input.IssueId));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.AssignTeam)]
    public async Task<IssueDto> ReassignTeamAsync(ReassignIssueTeamDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await EnsureIssueVisibleAsync(input.IssueId, scope);
        await _currentUserScope.EnsureTeamInScopeAsync(input.TeamId);

        await _issueManager.AssignTeamAsync(
            input.IssueId,
            input.TeamId,
            isReassignment: true,
            CurrentUserId());

        return IssueDtoMapper.Map(await GetIssueRowAsync(input.IssueId));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.SubmitResolution)]
    [RemoteService(IsEnabled = false)]
    public async Task<IssueDto> SubmitResolutionAsync(SubmitResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetIssueRowAsync(input.IssueId);

        if (!IsVisible(issue, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        await EnsureTeamSupervisorAsync(issue.CurrentTeamId);

        var saved = await _fileAcceptor.AcceptAsync(
            issue.Id,
            "resolutions",
            input.Files,
            IssueConsts.MaxResolutionAttachmentCount);

        try
        {
            await _issueManager.SubmitResolutionAsync(
                issue.Id,
                CurrentUserId(),
                input.Description,
                saved);
        }
        catch
        {
            /* Blobs sit outside the database transaction; a rejected state change must not leak them. */
            await _fileAcceptor.DeleteAsync(saved);
            throw;
        }

        return IssueDtoMapper.Map(await GetIssueRowAsync(issue.Id));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.Verify)]
    public async Task<IssueDto> ApproveResolutionAsync(ApproveResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await EnsureIssueVisibleAsync(input.IssueId, scope);

        await _issueManager.ApproveResolutionAsync(input.IssueId, input.AttemptId, CurrentUserId());

        return IssueDtoMapper.Map(await GetIssueRowAsync(input.IssueId));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.RejectResolution)]
    public async Task<IssueDto> RejectResolutionAsync(RejectResolutionDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        EnsureBranchLevel(scope);
        await EnsureIssueVisibleAsync(input.IssueId, scope);

        await _issueManager.RejectResolutionAsync(
            input.IssueId,
            input.AttemptId,
            input.Reason,
            CurrentUserId());

        return IssueDtoMapper.Map(await GetIssueRowAsync(input.IssueId));
    }

    [Authorize(MunicipalityAdminPermissions.Issues.MarkWorkReady)]
    public async Task MarkWorkReadyAsync(MarkWorkReadyDto input)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var issue = await GetIssueRowAsync(input.IssueId);

        if (!IsVisible(issue, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        /* Who may raise it is checked here; what the workflow does with it belongs to the manager. */
        await EnsureTeamEmployeeAsync(issue.CurrentTeamId);

        await _issueManager.MarkWorkReadyAsync(issue.Id, CurrentUserId());
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var file = await _issueQueryStore.GetImageFileAsync(issueId, imageId)
                   ?? throw MunicipalityExceptions.NotFound();

        if (!IsVisible(file, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        return await ReadAsync(file);
    }

    [Authorize(MunicipalityAdminPermissions.Issues.View)]
    public async Task<FileContentDto> GetResolutionAttachmentAsync(
        Guid issueId,
        Guid attemptId,
        Guid attachmentId)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var file = await _issueQueryStore.GetResolutionAttachmentFileAsync(
            issueId,
            attemptId,
            attachmentId)
                   ?? throw MunicipalityExceptions.NotFound();

        if (!IsVisible(file, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }

        return await ReadAsync(file);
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

    private async Task<IssueListRow> GetIssueRowAsync(Guid id)
    {
        return await _issueQueryStore.GetListRowAsync(id)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private async Task EnsureIssueVisibleAsync(Guid id, UserScope scope)
    {
        var row = await _issueQueryStore.GetListRowAsync(id);

        if (row == null || !IsVisible(row, scope))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    private static bool IsVisible(IssueListRow row, UserScope scope)
    {
        return IsVisible(row.MunicipalityId, row.CurrentTeamId, scope);
    }

    /// <summary>
    /// A file is visible exactly when the issue that owns it is, which is why the projection carries
    /// the parent's two scope columns instead of leaving the check to load the aggregate.
    /// </summary>
    private static bool IsVisible(IssueFileReferenceRow file, UserScope scope)
    {
        return IsVisible(file.IssueMunicipalityId, file.IssueCurrentTeamId, scope);
    }

    private static bool IsVisible(Guid municipalityId, Guid? currentTeamId, UserScope scope)
    {
        if (scope.IsGlobal)
        {
            return true;
        }

        return scope.IsTeamScoped
            ? currentTeamId.HasValue && scope.TeamIds.Contains(currentTeamId.Value)
            : scope.MunicipalityIds.Contains(municipalityId);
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

    private async Task<FileContentDto> ReadAsync(IssueFileReferenceRow file)
    {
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
}
