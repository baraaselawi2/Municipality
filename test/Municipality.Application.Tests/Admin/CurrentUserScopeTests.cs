using System;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Admin.Organizations;
using Municipality.Admin.Teams;
using Municipality.Identity;
using Municipality.Organizations;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Modularity;
using Xunit;

namespace Municipality.Admin;

/// <summary>
/// The fail-closed contract: what a principal may see comes only from their own bindings, and a
/// record outside that set answers exactly like a record that does not exist.
/// </summary>
public abstract class CurrentUserScopeTests<TStartupModule> : AdminScopeTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    [Fact]
    public async Task Superadmin_Without_Any_Assignment_Sees_The_Whole_Country()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var scope = await Scope.ResolveAsync();

            scope.IsGlobal.ShouldBeTrue();

            var result = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

            foreach (var organization in tree.AllOrganizations)
            {
                result.Items.ShouldContain(x => x.Id == organization.Id);
            }

            /* Nothing to gate on, so a new branch is still reachable. */
            var otherMinistry = await Organizations.CreateAsync(new CreateOrganizationDto
            {
                Name = UniqueName("Ministry"),
                Type = OrganizationType.Ministry
            });

            otherMinistry.Id.ShouldNotBe(tree.Ministry.Id);
        }
    }

    [Fact]
    public async Task An_Unbound_User_With_Granted_Permissions_Sees_Nothing()
    {
        var tree = await CreateTreeAsync();

        /* The Municipality role carries Teams.Create and Organizations.View in the grant matrix, yet
         * without a binding there is no branch to apply them to. */
        var unbound = await CreateUserAsync(MunicipalityRoleNames.Municipality);

        using (ActAs(unbound))
        {
            var scope = await Scope.ResolveAsync();

            scope.IsGlobal.ShouldBeFalse();
            scope.OrganizationIds.ShouldBeEmpty();
            scope.MunicipalityIds.ShouldBeEmpty();
            scope.TeamIds.ShouldBeEmpty();

            var result = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

            result.TotalCount.ShouldBe(0);
            result.Items.ShouldBeEmpty();

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.GetAsync(tree.FirstMunicipality.Id)));

            /* The same answer on the write side: a grant does not open a door the scope never had. */
            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("City"),
                    Type = OrganizationType.Municipality,
                    ParentOrganizationId = tree.FirstGovernorate.Id
                })));

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.CreateAsync(new CreateTeamDto
                {
                    MunicipalityId = tree.FirstMunicipality.Id,
                    Name = UniqueName("Team")
                })));
        }
    }

    [Fact]
    public async Task An_Unauthenticated_Caller_Has_An_Empty_Scope()
    {
        await CreateTreeAsync();

        using (ActAsUnauthenticated())
        {
            var scope = await Scope.ResolveAsync();

            scope.IsGlobal.ShouldBeFalse();
            scope.UserId.ShouldBe(Guid.Empty);
            scope.OrganizationIds.ShouldBeEmpty();

            var result = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

            result.TotalCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task The_Built_In_Admin_Is_Unscoped_Until_Granted_SuperAdmin()
    {
        /* No impersonation here: this is the principal the test fixture signs in by default, which is
         * the template's built-in admin account. It holds none of the seven roles and has no binding,
         * so Phase 2 answers with an empty scope - the Development seeder is what promotes it. */
        var tree = await CreateTreeAsync();

        var scope = await Scope.ResolveAsync();

        scope.IsGlobal.ShouldBeFalse();
        scope.OrganizationIds.ShouldBeEmpty();

        var result = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

        result.TotalCount.ShouldBe(0);

        ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
            () => Organizations.GetAsync(tree.Ministry.Id)));
    }

    [Fact]
    public async Task A_Bound_Municipality_Officer_Sees_Only_Their_Own_Municipality()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        using (ActAs(officer))
        {
            var scope = await Scope.ResolveAsync();

            scope.IsGlobal.ShouldBeFalse();
            ShouldBeTheSameSet(scope.OrganizationIds, tree.FirstMunicipality.Id);
            ShouldBeTheSameSet(scope.MunicipalityIds, tree.FirstMunicipality.Id);

            var visible = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

            visible.TotalCount.ShouldBe(1);
            visible.Items.Single().Id.ShouldBe(tree.FirstMunicipality.Id);

            await Organizations.GetAsync(tree.FirstMunicipality.Id);

            foreach (var hidden in new[]
                     {
                         tree.Ministry.Id,
                         tree.FirstGovernorate.Id,
                         tree.SecondGovernorate.Id,
                         tree.SecondMunicipality.Id,
                         tree.ThirdMunicipality.Id
                     })
            {
                ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                    () => Organizations.GetAsync(hidden)));
            }
        }
    }

    [Fact]
    public async Task A_Governorate_Officer_Sees_Its_Branch_But_Not_The_Sibling_Branch()
    {
        var tree = await CreateTreeAsync();

        var governorate = await CreateUserAsync(MunicipalityRoleNames.Governorate);
        await BindAsync(tree, governorate, tree.FirstGovernorate);

        var firstTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var secondTeam = await CreateTeamAsync(tree, tree.SecondMunicipality);
        var siblingTeam = await CreateTeamAsync(tree, tree.ThirdMunicipality);

        using (ActAs(governorate))
        {
            var scope = await Scope.ResolveAsync();

            ShouldBeTheSameSet(
                scope.OrganizationIds,
                tree.FirstGovernorate.Id,
                tree.FirstMunicipality.Id,
                tree.SecondMunicipality.Id);

            ShouldBeTheSameSet(scope.MunicipalityIds, tree.FirstMunicipality.Id, tree.SecondMunicipality.Id);
            ShouldBeTheSameSet(scope.TeamIds, firstTeam.Id, secondTeam.Id);

            /* The Ministry above the branch is not part of it. */
            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.GetAsync(tree.Ministry.Id)));

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetAsync(siblingTeam.Id)));

            var teams = await Teams.GetListAsync(new GetTeamsInput { MaxResultCount = 100 });

            teams.TotalCount.ShouldBe(2);
            ShouldBeTheSameSet(teams.Items.Select(x => x.Id), firstTeam.Id, secondTeam.Id);
        }
    }

    [Fact]
    public async Task A_Municipality_Officer_Reaches_Every_Team_In_Their_Municipality()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var ownTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var otherTeamInMunicipality = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var neighbouringTeam = await CreateTeamAsync(tree, tree.SecondMunicipality);

        using (ActAs(officer))
        {
            var scope = await Scope.ResolveAsync();

            ShouldBeTheSameSet(scope.TeamIds, ownTeam.Id, otherTeamInMunicipality.Id);

            var teams = await Teams.GetListAsync(new GetTeamsInput { MaxResultCount = 100 });

            teams.TotalCount.ShouldBe(2);
            ShouldBeTheSameSet(teams.Items.Select(x => x.Id), ownTeam.Id, otherTeamInMunicipality.Id);

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetAsync(neighbouringTeam.Id)));
        }
    }

    [Fact]
    public async Task An_Employee_Sees_Only_Its_Own_Team_Inside_Its_Municipality()
    {
        var tree = await CreateTreeAsync();

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);

        var ownTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var colleagueTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        await AddEmployeeAsync(tree, ownTeam, employee);

        using (ActAs(employee))
        {
            var scope = await Scope.ResolveAsync();

            ShouldBeTheSameSet(scope.TeamIds, ownTeam.Id);

            /* The municipality itself stays visible: the employee still reports into it. */
            ShouldBeTheSameSet(scope.OrganizationIds, tree.FirstMunicipality.Id);
            await Organizations.GetAsync(tree.FirstMunicipality.Id);

            var teams = await Teams.GetListAsync(new GetTeamsInput { MaxResultCount = 100 });

            teams.Items.Single().Id.ShouldBe(ownTeam.Id);

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetAsync(colleagueTeam.Id)));
        }
    }

    [Fact]
    public async Task Replacing_The_Supervisor_Takes_The_Old_Supervisors_Team_Away()
    {
        var tree = await CreateTreeAsync();

        var first = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        var second = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, first, tree.FirstMunicipality);
        await BindAsync(tree, second, tree.FirstMunicipality);

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        await AssignSupervisorAsync(tree, team, first);

        using (ActAs(first))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, team.Id);
        }

        await AssignSupervisorAsync(tree, team, second);

        using (ActAs(first))
        {
            var scope = await Scope.ResolveAsync();

            /* Only the team assignment moved; the municipality binding is untouched. */
            scope.TeamIds.ShouldBeEmpty();
            ShouldBeTheSameSet(scope.OrganizationIds, tree.FirstMunicipality.Id);

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(() => Teams.GetAsync(team.Id)));
        }

        using (ActAs(second))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, team.Id);
        }
    }

    [Fact]
    public async Task Visibility_Does_Not_Depend_On_IsActive()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var governorate = await CreateUserAsync(MunicipalityRoleNames.Governorate);
        await BindAsync(tree, governorate, tree.FirstGovernorate);

        using (ActAs(tree.SuperAdmin))
        {
            /* Both calls are legal here: the municipality is a leaf without teams, and a team has no
             * children that could block it. */
            await Organizations.SetIsActiveAsync(
                tree.SecondMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            await Teams.SetIsActiveAsync(team.Id, new SetTeamIsActiveDto { IsActive = false });
        }

        using (ActAs(governorate))
        {
            var scope = await Scope.ResolveAsync();

            ShouldBeTheSameSet(
                scope.OrganizationIds,
                tree.FirstGovernorate.Id,
                tree.FirstMunicipality.Id,
                tree.SecondMunicipality.Id);

            ShouldBeTheSameSet(scope.TeamIds, team.Id);

            var organizations = await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 });

            organizations.TotalCount.ShouldBe(3);
            organizations.Items.ShouldContain(x => x.Id == tree.SecondMunicipality.Id && !x.IsActive);

            /* A deactivated team stays reachable, so the work already inside it does not vanish. */
            await Teams.GetAsync(team.Id);

            var teams = await Teams.GetListAsync(new GetTeamsInput { MaxResultCount = 100 });

            teams.Items.ShouldContain(x => x.Id == team.Id && !x.IsActive);
        }
    }

    [Fact]
    public async Task Hidden_And_Missing_Answer_With_The_Same_Reply()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var ownTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var hiddenTeam = await CreateTeamAsync(tree, tree.ThirdMunicipality);

        var foreignEmployee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, foreignEmployee, tree.ThirdMunicipality);

        using (ActAs(officer))
        {
            var missingOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.GetAsync(Guid.NewGuid()));

            var hiddenOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.GetAsync(tree.ThirdMunicipality.Id));

            hiddenOrganization.Code.ShouldBe(missingOrganization.Code);
            hiddenOrganization.Message.ShouldBe(missingOrganization.Message);

            var missingTeam = await Should.ThrowAsync<UserFriendlyException>(() => Teams.GetAsync(Guid.NewGuid()));
            var hiddenTeamReply = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetAsync(hiddenTeam.Id));

            hiddenTeamReply.Code.ShouldBe(missingTeam.Code);
            hiddenTeamReply.Message.ShouldBe(missingTeam.Message);

            /* A write names the same reply, so a probe cannot read existence off a failed update. */
            var hiddenUpdate = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.UpdateAsync(hiddenTeam.Id, new UpdateTeamDto { Name = UniqueName("Team") }));

            hiddenUpdate.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);

            /* The team is the officer's own, so this is the user-id probe: a user from another branch
             * must answer like an unknown user, not like a policy complaint about a real one. */
            var hiddenMember = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = ownTeam.Id,
                    EmployeeId = foreignEmployee.Id
                }));

            hiddenMember.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);
        }
    }
}
