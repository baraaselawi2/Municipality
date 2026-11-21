using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Municipality.Identity;
using Municipality.Organizations;
using Municipality.Teams;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace Municipality.Admin.Authorization;

/// <summary>
/// Builds the caller's scope from their own assignments. Whether a caller sees every team of their
/// municipalities or only the teams they personally belong to is decided by their role, not by
/// whether a team assignment happens to exist right now: a Supervisor or Employee whose assignment
/// ended must lose the team, not inherit the whole municipality. Nothing here looks at IsActive, so a
/// deactivated municipality or team stays visible to the Governorate and Ministry above it.
/// </summary>
public class CurrentUserScope : ICurrentUserScope, ITransientDependency
{
    private static readonly string[] BranchScopedRoleNames =
    [
        MunicipalityRoleNames.Ministry,
        MunicipalityRoleNames.Governorate,
        MunicipalityRoleNames.Municipality
    ];

    private static readonly string[] TeamScopedRoleNames =
    [
        MunicipalityRoleNames.Supervisor,
        MunicipalityRoleNames.Employee
    ];
    private readonly ICurrentUser _currentUser;
    private readonly MunicipalityScopeOptions _scopeOptions;
    private readonly IOrganizationQueryStore _organizationQueryStore;
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;

    private Task<UserScope>? _scopeTask;

    public CurrentUserScope(
        ICurrentUser currentUser,
        IOptions<MunicipalityScopeOptions> scopeOptions,
        IOrganizationQueryStore organizationQueryStore,
        IUserOrganizationAssignmentRepository userOrganizationAssignmentRepository,
        ITeamRepository teamRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository)
    {
        _currentUser = currentUser;
        _scopeOptions = scopeOptions.Value;
        _organizationQueryStore = organizationQueryStore;
        _userOrganizationAssignmentRepository = userOrganizationAssignmentRepository;
        _teamRepository = teamRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
    }

    public Task<UserScope> ResolveAsync(CancellationToken cancellationToken = default)
    {
        /* One resolution per request: scope is a property of the principal, not of the call. */
        return _scopeTask ??= ResolveCoreAsync(cancellationToken);
    }

    public async Task EnsureOrganizationInScopeAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveAsync(cancellationToken);

        if (!scope.IsGlobal && !scope.OrganizationIds.Contains(organizationId))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    public async Task EnsureMunicipalityInScopeAsync(
        Guid municipalityId,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveAsync(cancellationToken);

        if (!scope.IsGlobal && !scope.MunicipalityIds.Contains(municipalityId))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    public async Task<Team> GetTeamInScopeAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveAsync(cancellationToken);

        if (!scope.IsGlobal && !scope.TeamIds.Contains(teamId))
        {
            throw MunicipalityExceptions.NotFound();
        }

        return await _teamRepository.FindAsync(teamId, cancellationToken: cancellationToken)
               ?? throw MunicipalityExceptions.NotFound();
    }

    public async Task EnsureTeamInScopeAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        await GetTeamInScopeAsync(teamId, cancellationToken);
    }

    public async Task EnsureUserInScopeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveAsync(cancellationToken);

        if (scope.IsGlobal)
        {
            return;
        }

        if (!await IsUserInScopeAsync(scope, userId, cancellationToken))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    public async Task EnsureUserAssignableAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveAsync(cancellationToken);

        if (scope.IsGlobal)
        {
            return;
        }

        var bindings = await GetBindingsAsync(userId, cancellationToken);

        if (bindings.OrganizationId == null && bindings.TeamIds.Count == 0)
        {
            return;
        }

        if (!IsInScope(scope, bindings))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    private async Task<bool> IsUserInScopeAsync(
        UserScope scope,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return IsInScope(scope, await GetBindingsAsync(userId, cancellationToken));
    }

    private static bool IsInScope(UserScope scope, UserBindings bindings)
    {
        if (bindings.OrganizationId.HasValue &&
            scope.OrganizationIds.Contains(bindings.OrganizationId.Value))
        {
            return true;
        }

        return bindings.TeamIds.Any(teamId => scope.TeamIds.Contains(teamId));
    }

    private async Task<UserBindings> GetBindingsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var assignment = await _userOrganizationAssignmentRepository
            .FindCurrentByUserIdAsync(userId, cancellationToken);

        return new UserBindings(
            assignment?.OrganizationId,
            await GetOwnTeamIdsAsync(userId, cancellationToken));
    }

    private record UserBindings(Guid? OrganizationId, List<Guid> TeamIds);

    private async Task<UserScope> ResolveCoreAsync(CancellationToken cancellationToken)
    {
        var userId = _currentUser.Id;

        if (userId == null)
        {
            return UserScope.Empty(Guid.Empty);
        }

        if (IsGloballyScoped())
        {
            return new UserScope(
                userId.Value,
                IsGlobal: true,
                new List<Guid>(),
                new List<Guid>(),
                new List<Guid>());
        }

        var organizationIds = new HashSet<Guid>();
        var municipalityIds = new HashSet<Guid>();

        var assignedOrganization = await GetAssignedOrganizationAsync(userId.Value, cancellationToken);

        if (assignedOrganization != null)
        {
            var subtree = new List<OrganizationScopeRow> { assignedOrganization };
            subtree.AddRange(await _organizationQueryStore
                .GetDescendantScopeRowsAsync(assignedOrganization.Id, cancellationToken: cancellationToken));

            AddToScope(subtree, organizationIds, municipalityIds);
        }

        if (IsTeamScoped())
        {
            var ownTeamIds = await GetOwnTeamIdsAsync(userId.Value, cancellationToken);

            if (ownTeamIds.Count > 0)
            {
                /* The team's own municipality joins the visible organizations, so a member can still
                 * read the branch they work in. */
                var ownMunicipalityIds = (await _teamRepository
                        .GetListAsync(x => ownTeamIds.Contains(x.Id), false, cancellationToken))
                    .Select(x => x.MunicipalityId)
                    .Distinct()
                    .ToList();

                AddToScope(
                    await _organizationQueryStore.GetScopeRowsAsync(
                        ownMunicipalityIds,
                        cancellationToken),
                    organizationIds,
                    municipalityIds);
            }

            return new UserScope(
                userId.Value,
                IsGlobal: false,
                organizationIds.ToList(),
                municipalityIds.ToList(),
                ownTeamIds,
                IsTeamScoped: true);
        }

        var teamsInScope = await _teamRepository.GetListAsync(
            x => municipalityIds.Contains(x.MunicipalityId),
            false,
            cancellationToken);

        return new UserScope(
            userId.Value,
            IsGlobal: false,
            organizationIds.ToList(),
            municipalityIds.ToList(),
            teamsInScope.Select(x => x.Id).ToList());
    }

    private bool IsTeamScoped()
    {
        var roleNames = _currentUser.Roles;

        /* A branch manager outranks the team-level roles when both are held: managing the municipality
         * means seeing all of its teams. */
        if (roleNames.Any(roleName => BranchScopedRoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase)))
        {
            return false;
        }

        return roleNames.Any(roleName => TeamScopedRoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase));
    }

    private bool IsGloballyScoped()
    {
        var globalRoleNames = _scopeOptions.GlobalScopeRoleNames;

        if (globalRoleNames == null || globalRoleNames.Count == 0)
        {
            return false;
        }

        return _currentUser.Roles.Any(roleName =>
            globalRoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase));
    }

    private async Task<OrganizationScopeRow?> GetAssignedOrganizationAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var assignment = await _userOrganizationAssignmentRepository
            .FindCurrentByUserIdAsync(userId, cancellationToken);

        if (assignment == null)
        {
            return null;
        }

        /* Scope reads two columns of the assigned node, not the node: an aggregate here would carry
         * the municipality's whole polygon into every authorized request. */
        return await _organizationQueryStore
            .GetScopeRowAsync(assignment.OrganizationId, cancellationToken);
    }

    private async Task<List<Guid>> GetOwnTeamIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var teamIds = new List<Guid>();

        var employeeAssignment = await _employeeTeamAssignmentRepository
            .FindCurrentByEmployeeIdAsync(userId, cancellationToken);

        if (employeeAssignment != null)
        {
            teamIds.Add(employeeAssignment.TeamId);
        }

        var supervisorAssignment = await _supervisorTeamAssignmentRepository
            .FindCurrentBySupervisorIdAsync(userId, cancellationToken);

        if (supervisorAssignment != null && !teamIds.Contains(supervisorAssignment.TeamId))
        {
            teamIds.Add(supervisorAssignment.TeamId);
        }

        return teamIds;
    }

    private static void AddToScope(
        IEnumerable<OrganizationScopeRow> organizations,
        HashSet<Guid> organizationIds,
        HashSet<Guid> municipalityIds)
    {
        foreach (var organization in organizations)
        {
            organizationIds.Add(organization.Id);

            if (organization.Type == OrganizationType.Municipality)
            {
                municipalityIds.Add(organization.Id);
            }
        }
    }
}
