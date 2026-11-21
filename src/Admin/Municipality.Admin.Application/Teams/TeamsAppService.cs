using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Teams;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace Municipality.Admin.Teams;

/* Only the leaf permissions appear in the grant matrix, so each method names its own leaf instead
 * of relying on a class-level group permission nobody is granted. */
public class TeamsAppService : MunicipalityAdminAppService, ITeamsAppService
{
    private readonly TeamManager _teamManager;
    private readonly ITeamRepository _teamRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly ICurrentUserScope _currentUserScope;

    public TeamsAppService(
        TeamManager teamManager,
        ITeamRepository teamRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository,
        IRepository<IdentityUser, Guid> userRepository,
        ICurrentUserScope currentUserScope)
    {
        _teamManager = teamManager;
        _teamRepository = teamRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
        _userRepository = userRepository;
        _currentUserScope = currentUserScope;
    }

    [Authorize(MunicipalityAdminPermissions.Teams.View)]
    public async Task<TeamDto> GetAsync(Guid id)
    {
        return Map(await _currentUserScope.GetTeamInScopeAsync(id));
    }

    [Authorize(MunicipalityAdminPermissions.Teams.View)]
    public async Task<TeamMembersDto> GetMembersAsync(Guid id, GetTeamMembersInput input)
    {
        var team = await _currentUserScope.GetTeamInScopeAsync(id);

        var supervisorAssignment = await _supervisorTeamAssignmentRepository.FindCurrentByTeamIdAsync(team.Id);

        var employeeCount = await _employeeTeamAssignmentRepository.GetCurrentCountByTeamIdAsync(team.Id);

        var employeeAssignments = await _employeeTeamAssignmentRepository.GetCurrentListByTeamIdAsync(
            team.Id,
            input.SkipCount,
            input.MaxResultCount);

        var userIds = employeeAssignments.Select(x => x.EmployeeId).ToList();

        if (supervisorAssignment != null)
        {
            userIds.Add(supervisorAssignment.SupervisorId);
        }

        var userById = userIds.Count == 0
            ? new Dictionary<Guid, IdentityUser>()
            : (await _userRepository.GetListAsync(x => userIds.Contains(x.Id), includeDetails: false))
                .ToDictionary(x => x.Id);

        return new TeamMembersDto
        {
            TeamId = team.Id,
            Supervisor = supervisorAssignment == null
                ? null
                : MapDetail(Map(supervisorAssignment), userById),
            Employees = employeeAssignments
                .Select(x => MapDetail(Map(x), userById))
                .ToList(),
            EmployeeCount = employeeCount
        };
    }

    [Authorize(MunicipalityAdminPermissions.Teams.View)]
    public async Task<PagedResultDto<TeamDto>> GetListAsync(GetTeamsInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        var filter = new TeamListFilter(
            scope.IsGlobal ? null : scope.TeamIds,
            input.MunicipalityId,
            input.Name,
            input.IsActive);

        var totalCount = await _teamRepository.GetCountAsync(filter);

        var teams = await _teamRepository.GetPagedListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<TeamDto>(totalCount, teams.Select(Map).ToList());
    }

    [Authorize(MunicipalityAdminPermissions.Teams.Create)]
    public async Task<TeamDto> CreateAsync(CreateTeamDto input)
    {
        await _currentUserScope.EnsureMunicipalityInScopeAsync(input.MunicipalityId);

        var team = await _teamManager.CreateAsync(input.MunicipalityId, input.Name);

        return Map(team);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.Update)]
    public async Task<TeamDto> UpdateAsync(Guid id, UpdateTeamDto input)
    {
        /* Reading the team through the scope is what makes an out-of-scope id and a missing id
         * answer the same way before any write happens. */
        await _currentUserScope.GetTeamInScopeAsync(id);

        var team = await _teamManager.UpdateAsync(id, input.Name);

        return Map(team);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.Update)]
    public async Task<TeamDto> SetIsActiveAsync(Guid id, SetTeamIsActiveDto input)
    {
        await _currentUserScope.GetTeamInScopeAsync(id);

        var team = await _teamManager.SetIsActiveAsync(id, input.IsActive);

        return Map(team);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.AssignSupervisor)]
    public async Task<TeamMemberDto> AssignSupervisorToTeamAsync(AssignSupervisorToTeamDto input)
    {
        var team = await _currentUserScope.GetTeamInScopeAsync(input.TeamId);

        await _currentUserScope.EnsureUserInScopeAsync(input.SupervisorId);

        var assignment = await _teamManager.AssignSupervisorAsync(
            team.Id,
            input.SupervisorId,
            CurrentUser.Id!.Value);

        return Map(assignment);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.AssignSupervisor)]
    public async Task RemoveSupervisorFromTeamAsync(RemoveSupervisorFromTeamDto input)
    {
        var team = await _currentUserScope.GetTeamInScopeAsync(input.TeamId);

        await _currentUserScope.EnsureUserInScopeAsync(input.SupervisorId);

        await _teamManager.RemoveSupervisorAsync(team.Id, input.SupervisorId);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.ManageMembers)]
    public async Task<TeamMemberDto> AddEmployeeToTeamAsync(AddEmployeeToTeamDto input)
    {
        var team = await _currentUserScope.GetTeamInScopeAsync(input.TeamId);

        await _currentUserScope.EnsureUserInScopeAsync(input.EmployeeId);

        var assignment = await _teamManager.AddEmployeeAsync(
            team.Id,
            input.EmployeeId,
            CurrentUser.Id!.Value);

        return Map(assignment);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.ManageMembers)]
    public async Task RemoveEmployeeFromTeamAsync(RemoveEmployeeFromTeamDto input)
    {
        var team = await _currentUserScope.GetTeamInScopeAsync(input.TeamId);

        await _currentUserScope.EnsureUserInScopeAsync(input.EmployeeId);

        await _teamManager.RemoveEmployeeAsync(team.Id, input.EmployeeId);
    }

    [Authorize(MunicipalityAdminPermissions.Teams.ManageMembers)]
    public async Task<TeamMemberDto> TransferEmployeeAsync(TransferEmployeeDto input)
    {
        var targetTeam = await _currentUserScope.GetTeamInScopeAsync(input.TargetTeamId);

        await _currentUserScope.EnsureUserInScopeAsync(input.EmployeeId);

        /* The team the employee is leaving has to be visible too, otherwise a caller who shares the
         * municipality but not the source team could move someone out of a team they cannot see. */
        var currentAssignment = await _employeeTeamAssignmentRepository
            .FindCurrentByEmployeeIdAsync(input.EmployeeId);

        if (currentAssignment != null)
        {
            await _currentUserScope.EnsureTeamInScopeAsync(currentAssignment.TeamId);
        }

        var assignment = await _teamManager.TransferEmployeeAsync(
            input.EmployeeId,
            targetTeam.Id,
            CurrentUser.Id!.Value);

        return Map(assignment);
    }

    /// <summary>
    /// The assignment row plus the identity it points at. Taking the mapped member rather than six
    /// positional ids is what keeps the two member kinds from being interchangeable arguments.
    /// </summary>
    private static TeamMemberDetailDto MapDetail(
        TeamMemberDto member,
        IReadOnlyDictionary<Guid, IdentityUser> userById)
    {
        userById.TryGetValue(member.UserId, out var user);

        return new TeamMemberDetailDto
        {
            Id = member.Id,
            TeamId = member.TeamId,
            UserId = member.UserId,
            UserName = user?.UserName,
            Name = user?.Name,
            Surname = user?.Surname,
            Email = user?.Email,
            AssignedAt = member.AssignedAt,
            AssignedBy = member.AssignedBy
        };
    }

    private static TeamDto Map(Team team)
    {
        return new TeamDto
        {
            Id = team.Id,
            MunicipalityId = team.MunicipalityId,
            Name = team.Name,
            IsActive = team.IsActive
        };
    }

    private static TeamMemberDto Map(EmployeeTeamAssignment assignment)
    {
        return new TeamMemberDto
        {
            Id = assignment.Id,
            TeamId = assignment.TeamId,
            UserId = assignment.EmployeeId,
            AssignedAt = assignment.AssignedAt,
            AssignedBy = assignment.AssignedBy
        };
    }

    private static TeamMemberDto Map(SupervisorTeamAssignment assignment)
    {
        return new TeamMemberDto
        {
            Id = assignment.Id,
            TeamId = assignment.TeamId,
            UserId = assignment.SupervisorId,
            AssignedAt = assignment.AssignedAt,
            AssignedBy = assignment.AssignedBy
        };
    }
}
