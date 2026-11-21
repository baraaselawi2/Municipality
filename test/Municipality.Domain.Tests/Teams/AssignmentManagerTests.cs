using System;
using System.Threading.Tasks;
using Municipality.Identity;
using Municipality.Organizations;
using Municipality.Teams;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Xunit;

namespace Municipality.Domain.Teams;

/// <summary>
/// The Phase 2.1 assignment rules measured at the domain services themselves, without any scope or
/// authorization in front of them.
/// </summary>
public abstract class AssignmentManagerTests<TStartupModule> : MunicipalityDomainTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly string _nameToken = Guid.NewGuid().ToString("N");

    private int _sequence;

    private readonly OrganizationManager _organizationManager;
    private readonly TeamManager _teamManager;
    private readonly IdentityUserManager _identityUserManager;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;

    protected AssignmentManagerTests()
    {
        _organizationManager = GetRequiredService<OrganizationManager>();
        _teamManager = GetRequiredService<TeamManager>();
        _identityUserManager = GetRequiredService<IdentityUserManager>();
        _supervisorTeamAssignmentRepository = GetRequiredService<ISupervisorTeamAssignmentRepository>();
        _userOrganizationAssignmentRepository = GetRequiredService<IUserOrganizationAssignmentRepository>();
    }

    [Fact]
    public async Task A_Supervisor_Who_Leads_A_Team_Is_Refused_A_Second_One_And_Nothing_Moves()
    {
        var municipalityId = await CreateMunicipalityAsync();
        var firstTeamId = await CreateTeamAsync(municipalityId);
        var secondTeamId = await CreateTeamAsync(municipalityId);
        var supervisorId = await CreateBoundUserAsync(MunicipalityRoleNames.Supervisor, municipalityId);
        var assignedBy = Guid.NewGuid();

        var first = await WithUnitOfWorkAsync(
            () => _teamManager.AssignSupervisorAsync(firstTeamId, supervisorId, assignedBy));

        var refused = await Should.ThrowAsync<UserFriendlyException>(
            () => WithUnitOfWorkAsync(
                () => _teamManager.AssignSupervisorAsync(secondTeamId, supervisorId, assignedBy)));

        refused.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorAlreadyAssignedToTeam);

        await WithUnitOfWorkAsync(async () =>
        {
            var current = await _supervisorTeamAssignmentRepository.FindCurrentBySupervisorIdAsync(supervisorId);

            current.ShouldNotBeNull();
            current.Id.ShouldBe(first.Id);
            current.TeamId.ShouldBe(firstTeamId);

            (await _supervisorTeamAssignmentRepository.FindCurrentByTeamIdAsync(secondTeamId)).ShouldBeNull();
        });

        /* Naming the team they already lead stays an idempotent read, not a conflict. */
        var again = await WithUnitOfWorkAsync(
            () => _teamManager.AssignSupervisorAsync(firstTeamId, supervisorId, assignedBy));

        again.Id.ShouldBe(first.Id);
    }

    [Fact]
    public async Task Replacing_A_Teams_Supervisor_Ends_The_Old_Row_And_Removal_Frees_The_Supervisor()
    {
        var municipalityId = await CreateMunicipalityAsync();
        var teamId = await CreateTeamAsync(municipalityId);
        var otherTeamId = await CreateTeamAsync(municipalityId);
        var firstId = await CreateBoundUserAsync(MunicipalityRoleNames.Supervisor, municipalityId);
        var secondId = await CreateBoundUserAsync(MunicipalityRoleNames.Supervisor, municipalityId);
        var assignedBy = Guid.NewGuid();

        var original = await WithUnitOfWorkAsync(
            () => _teamManager.AssignSupervisorAsync(teamId, firstId, assignedBy));

        /* Team-side replacement is the normal operation and stays implicit. */
        var replacement = await WithUnitOfWorkAsync(
            () => _teamManager.AssignSupervisorAsync(teamId, secondId, assignedBy));

        replacement.Id.ShouldNotBe(original.Id);

        var notTheSupervisor = await Should.ThrowAsync<UserFriendlyException>(
            () => WithUnitOfWorkAsync(() => _teamManager.RemoveSupervisorAsync(teamId, firstId)));

        notTheSupervisor.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);

        await WithUnitOfWorkAsync(() => _teamManager.RemoveSupervisorAsync(teamId, secondId));

        var alreadyRemoved = await Should.ThrowAsync<UserFriendlyException>(
            () => WithUnitOfWorkAsync(() => _teamManager.RemoveSupervisorAsync(teamId, secondId)));

        alreadyRemoved.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);

        await WithUnitOfWorkAsync(async () =>
        {
            (await _supervisorTeamAssignmentRepository.FindCurrentByTeamIdAsync(teamId)).ShouldBeNull();

            /* Both rows stay as history with an end time. */
            (await _supervisorTeamAssignmentRepository.GetAsync(original.Id)).EndedAt.ShouldNotBeNull();
            (await _supervisorTeamAssignmentRepository.GetAsync(replacement.Id)).EndedAt.ShouldNotBeNull();
        });

        /* Once removed, the supervisor may lead a different team. */
        var moved = await WithUnitOfWorkAsync(
            () => _teamManager.AssignSupervisorAsync(otherTeamId, secondId, assignedBy));

        moved.TeamId.ShouldBe(otherTeamId);
        moved.Id.ShouldNotBe(replacement.Id);
    }

    [Fact]
    public async Task Removing_A_User_From_An_Organization_Ends_Only_The_Matching_Current_Binding()
    {
        var municipalityId = await CreateMunicipalityAsync();
        var otherMunicipalityId = await CreateMunicipalityAsync();
        var userId = await CreateBoundUserAsync(MunicipalityRoleNames.Municipality, municipalityId);

        var wrongOrganization = await Should.ThrowAsync<UserFriendlyException>(
            () => WithUnitOfWorkAsync(() => _organizationManager.RemoveUserAsync(userId, otherMunicipalityId)));

        wrongOrganization.Code.ShouldBe(MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);

        var binding = await WithUnitOfWorkAsync(
            () => _userOrganizationAssignmentRepository.FindCurrentByUserIdAsync(userId));

        binding.ShouldNotBeNull();

        await WithUnitOfWorkAsync(() => _organizationManager.RemoveUserAsync(userId, municipalityId));

        await WithUnitOfWorkAsync(async () =>
        {
            (await _userOrganizationAssignmentRepository.FindCurrentByUserIdAsync(userId)).ShouldBeNull();
            (await _userOrganizationAssignmentRepository.GetAsync(binding.Id)).EndedAt.ShouldNotBeNull();
        });

        var alreadyUnbound = await Should.ThrowAsync<UserFriendlyException>(
            () => WithUnitOfWorkAsync(() => _organizationManager.RemoveUserAsync(userId, municipalityId)));

        alreadyUnbound.Code.ShouldBe(MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);
    }

    private string UniqueName(string prefix)
    {
        return $"{prefix}-{++_sequence}-{_nameToken}";
    }

    private Task<Guid> CreateMunicipalityAsync()
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var ministry = await _organizationManager.CreateAsync(UniqueName("Ministry"), OrganizationType.Ministry);
            var governorate = await _organizationManager.CreateAsync(
                UniqueName("Governorate"),
                OrganizationType.Governorate,
                ministry.Id);
            var municipality = await _organizationManager.CreateAsync(
                UniqueName("City"),
                OrganizationType.Municipality,
                governorate.Id);

            return municipality.Id;
        });
    }

    private Task<Guid> CreateTeamAsync(Guid municipalityId)
    {
        return WithUnitOfWorkAsync(async () =>
            (await _teamManager.CreateAsync(municipalityId, UniqueName("Team"))).Id);
    }

    private Task<Guid> CreateBoundUserAsync(string roleName, Guid organizationId)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var userName = UniqueName("staff");
            var user = new IdentityUser(Guid.NewGuid(), userName, $"{userName}@example.invalid");

            (await _identityUserManager.CreateAsync(user)).CheckErrors();
            (await _identityUserManager.SetRolesAsync(user, new[] { roleName })).CheckErrors();

            await _organizationManager.AssignUserAsync(user.Id, organizationId);

            return user.Id;
        });
    }
}
