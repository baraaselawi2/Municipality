using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.Timing;
using Municipality.Identity;
using Municipality.Organizations;

namespace Municipality.Teams;

public class TeamManager : DomainService
{
    private readonly ITeamRepository _teamRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public TeamManager(
        ITeamRepository teamRepository,
        IOrganizationRepository organizationRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository,
        IUserOrganizationAssignmentRepository userOrganizationAssignmentRepository,
        IdentityUserManager userManager,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        _teamRepository = teamRepository;
        _organizationRepository = organizationRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
        _userOrganizationAssignmentRepository = userOrganizationAssignmentRepository;
        _userManager = userManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public virtual async Task<Team> CreateAsync(
        Guid municipalityId,
        string name,
        CancellationToken cancellationToken = default)
    {
        var municipality = await GetMunicipalityAsync(municipalityId, cancellationToken);

        if (await _teamRepository.FindByNameAsync(municipality.Id, name, cancellationToken) != null)
        {
            throw new UserFriendlyException(
                "A team with this name already exists in the municipality.",
                MunicipalityDomainErrorCodes.TeamNameAlreadyTaken);
        }

        var team = new Team(_guidGenerator.Create(), municipality.Id, name);

        await _teamRepository.InsertAsync(team, autoSave: true, cancellationToken);

        return team;
    }

    public virtual async Task<Team> UpdateAsync(
        Guid id,
        string name,
        CancellationToken cancellationToken = default)
    {
        var team = await GetExistingAsync(id, cancellationToken);

        if (team.Name != name)
        {
            if (await _teamRepository.FindByNameAsync(team.MunicipalityId, name, cancellationToken) != null)
            {
                throw new UserFriendlyException(
                    "A team with this name already exists in the municipality.",
                    MunicipalityDomainErrorCodes.TeamNameAlreadyTaken);
            }
        }

        team.ChangeName(name);

        await _teamRepository.UpdateAsync(team, autoSave: true, cancellationToken);

        return team;
    }

    public virtual async Task<Team> SetIsActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var team = await GetExistingAsync(id, cancellationToken);

        if (isActive)
        {
            team.Activate();
        }
        else
        {
            team.Deactivate();
        }

        await _teamRepository.UpdateAsync(team, autoSave: true, cancellationToken);

        return team;
    }

    public virtual async Task<SupervisorTeamAssignment> AssignSupervisorAsync(
        Guid teamId,
        Guid supervisorId,
        Guid assignedBy,
        CancellationToken cancellationToken = default)
    {
        var team = await GetExistingAsync(teamId, cancellationToken);

        team.EnsureAcceptsAssignments();

        await EnsureUserAssignedToMunicipalityAsync(
            supervisorId,
            team.MunicipalityId,
            MunicipalityRoleNames.Supervisor,
            cancellationToken);

        var currentForTeam = await _supervisorTeamAssignmentRepository
            .FindCurrentByTeamIdAsync(team.Id, cancellationToken);

        if (currentForTeam != null && currentForTeam.SupervisorId == supervisorId)
        {
            return currentForTeam;
        }

        /* Taking a supervisor away from the team they lead is never a side effect of staffing another
         * team; the caller removes them first. Replacing the supervisor of THIS team stays implicit. */
        if (await _supervisorTeamAssignmentRepository
                .FindCurrentBySupervisorIdAsync(supervisorId, cancellationToken) != null)
        {
            throw new UserFriendlyException(
                "The supervisor already leads another team. Remove them from that team first.",
                MunicipalityDomainErrorCodes.SupervisorAlreadyAssignedToTeam);
        }

        var now = _clock.Now;

        if (currentForTeam != null)
        {
            currentForTeam.End(now);
            await _supervisorTeamAssignmentRepository.UpdateAsync(currentForTeam, cancellationToken: cancellationToken);
        }

        var assignment = new SupervisorTeamAssignment(
            _guidGenerator.Create(),
            supervisorId,
            team.Id,
            assignedBy,
            now);

        await _supervisorTeamAssignmentRepository.InsertAsync(
            assignment,
            autoSave: true,
            cancellationToken);

        return assignment;
    }

    public virtual async Task<EmployeeTeamAssignment> AddEmployeeAsync(
        Guid teamId,
        Guid employeeId,
        Guid assignedBy,
        CancellationToken cancellationToken = default)
    {
        var team = await GetExistingAsync(teamId, cancellationToken);

        team.EnsureAcceptsAssignments();

        await EnsureUserAssignedToMunicipalityAsync(
            employeeId,
            team.MunicipalityId,
            MunicipalityRoleNames.Employee,
            cancellationToken);

        var current = await _employeeTeamAssignmentRepository
            .FindCurrentByEmployeeIdAsync(employeeId, cancellationToken);

        if (current != null)
        {
            if (current.TeamId == team.Id)
            {
                return current;
            }

            /* Moving an employee is TransferEmployeeAsync, not an implicit side effect of adding. */
            throw new UserFriendlyException(
                "The employee already belongs to another team.",
                MunicipalityDomainErrorCodes.EmployeeAlreadyAssignedToTeam);
        }

        var assignment = new EmployeeTeamAssignment(
            _guidGenerator.Create(),
            employeeId,
            team.Id,
            assignedBy,
            _clock.Now);

        await _employeeTeamAssignmentRepository.InsertAsync(assignment, autoSave: true, cancellationToken);

        return assignment;
    }

    public virtual async Task RemoveEmployeeAsync(
        Guid teamId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _employeeTeamAssignmentRepository
            .FindCurrentAsync(employeeId, teamId, cancellationToken);

        if (assignment == null)
        {
            throw new UserFriendlyException(
                "The employee does not currently belong to this team.",
                MunicipalityDomainErrorCodes.EmployeeNotInTeam);
        }

        assignment.End(_clock.Now);

        await _employeeTeamAssignmentRepository.UpdateAsync(assignment, autoSave: true, cancellationToken);
    }

    public virtual async Task RemoveSupervisorAsync(
        Guid teamId,
        Guid supervisorId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _supervisorTeamAssignmentRepository
            .FindCurrentByTeamIdAsync(teamId, cancellationToken);

        if (assignment == null || assignment.SupervisorId != supervisorId)
        {
            throw new UserFriendlyException(
                "The user is not the current supervisor of this team.",
                MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);
        }

        assignment.End(_clock.Now);

        await _supervisorTeamAssignmentRepository.UpdateAsync(assignment, autoSave: true, cancellationToken);
    }

    public virtual async Task<EmployeeTeamAssignment> TransferEmployeeAsync(
        Guid employeeId,
        Guid targetTeamId,
        Guid assignedBy,
        CancellationToken cancellationToken = default)
    {
        var current = await _employeeTeamAssignmentRepository
            .FindCurrentByEmployeeIdAsync(employeeId, cancellationToken);

        if (current == null)
        {
            throw new UserFriendlyException(
                "The employee does not currently belong to a team.",
                MunicipalityDomainErrorCodes.EmployeeNotAssignedToAnyTeam);
        }

        var sourceTeam = await GetExistingAsync(current.TeamId, cancellationToken);
        var targetTeam = await GetExistingAsync(targetTeamId, cancellationToken);

        if (sourceTeam.Id == targetTeam.Id)
        {
            return current;
        }

        /* A transfer stays inside one municipality: the employee's organization binding is what the
         * target team must match, and the calling scope has already been checked on both teams. */
        if (sourceTeam.MunicipalityId != targetTeam.MunicipalityId)
        {
            throw new UserFriendlyException(
                "An employee can only move between teams of the same municipality.",
                MunicipalityDomainErrorCodes.TeamMunicipalityMismatch);
        }

        targetTeam.EnsureAcceptsAssignments();

        await EnsureUserAssignedToMunicipalityAsync(
            employeeId,
            targetTeam.MunicipalityId,
            MunicipalityRoleNames.Employee,
            cancellationToken);

        var now = _clock.Now;

        current.End(now);
        await _employeeTeamAssignmentRepository.UpdateAsync(current, cancellationToken: cancellationToken);

        var assignment = new EmployeeTeamAssignment(
            _guidGenerator.Create(),
            employeeId,
            targetTeam.Id,
            assignedBy,
            now);

        await _employeeTeamAssignmentRepository.InsertAsync(assignment, autoSave: true, cancellationToken);

        return assignment;
    }

    private async Task<Team> GetExistingAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _teamRepository.FindAsync(id, cancellationToken: cancellationToken)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private async Task<Organization> GetMunicipalityAsync(Guid municipalityId, CancellationToken cancellationToken)
    {
        var municipality = await _organizationRepository
            .FindAsync(municipalityId, cancellationToken: cancellationToken);

        if (municipality == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        if (municipality.Type != OrganizationType.Municipality)
        {
            throw new UserFriendlyException(
                "Teams can only belong to a Municipality organization.",
                MunicipalityDomainErrorCodes.TeamMunicipalityTypeMismatch);
        }

        if (!municipality.IsActive)
        {
            throw new UserFriendlyException(
                "The municipality is deactivated.",
                MunicipalityDomainErrorCodes.TeamMunicipalityInactive);
        }

        return municipality;
    }

    private async Task EnsureUserAssignedToMunicipalityAsync(
        Guid userId,
        Guid municipalityId,
        string requiredRoleName,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        var assignment = await _userOrganizationAssignmentRepository
            .FindCurrentByUserIdAsync(userId, cancellationToken);

        if (assignment == null)
        {
            throw new UserFriendlyException(
                "Assign the user to the municipality before using them in a team.",
                MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);
        }

        if (assignment.OrganizationId != municipalityId)
        {
            throw new UserFriendlyException(
                "The user belongs to another municipality.",
                MunicipalityDomainErrorCodes.TeamMunicipalityMismatch);
        }

        var roleNames = await _userManager.GetRolesAsync(user);

        if (!OrganizationAssignmentRules.AllowsAssignment(roleNames, OrganizationType.Municipality, requiredRoleName))
        {
            throw new UserFriendlyException(
                $"The user must hold the {requiredRoleName} role.",
                MunicipalityDomainErrorCodes.UserRoleTeamRoleMismatch);
        }
    }
}
