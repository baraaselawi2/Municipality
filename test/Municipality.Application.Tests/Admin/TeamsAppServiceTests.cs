using System;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Admin.Organizations;
using Municipality.Admin.Teams;
using Municipality.Identity;
using Municipality.Organizations;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Xunit;

namespace Municipality.Admin;

/// <summary>
/// Team lifecycle and membership. Every state change goes through an aggregate method, and every
/// user the caller names has to be reachable by the caller first.
/// </summary>
public abstract class TeamsAppServiceTests<TStartupModule> : AdminScopeTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    [Fact]
    public async Task A_Team_Belongs_To_One_Active_Municipality_And_Owns_Its_Name_There()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var onGovernorate = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.CreateAsync(new CreateTeamDto
                {
                    MunicipalityId = tree.FirstGovernorate.Id,
                    Name = UniqueName("Team")
                }));

            onGovernorate.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamMunicipalityTypeMismatch);

            await Organizations.SetIsActiveAsync(
                tree.SecondMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            var onDeactivated = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.CreateAsync(new CreateTeamDto
                {
                    MunicipalityId = tree.SecondMunicipality.Id,
                    Name = UniqueName("Team")
                }));

            onDeactivated.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamMunicipalityInactive);

            /* The name is unique inside the municipality, not across the country. */
            var duplicate = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.CreateAsync(new CreateTeamDto
                {
                    MunicipalityId = tree.FirstMunicipality.Id,
                    Name = team.Name
                }));

            duplicate.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamNameAlreadyTaken);

            var sameNameElsewhere = await Teams.CreateAsync(new CreateTeamDto
            {
                MunicipalityId = tree.ThirdMunicipality.Id,
                Name = team.Name
            });

            sameNameElsewhere.MunicipalityId.ShouldBe(tree.ThirdMunicipality.Id);
        }
    }

    [Fact]
    public async Task Renaming_A_Team_Respects_The_Same_Name_Rule()
    {
        var tree = await CreateTreeAsync();

        var first = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var second = await CreateTeamAsync(tree, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var taken = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.UpdateAsync(first.Id, new UpdateTeamDto { Name = second.Name }));

            taken.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamNameAlreadyTaken);

            /* Keeping the current name is not a collision with itself. */
            var unchanged = await Teams.UpdateAsync(first.Id, new UpdateTeamDto { Name = first.Name });

            unchanged.Name.ShouldBe(first.Name);

            var renamed = await Teams.UpdateAsync(first.Id, new UpdateTeamDto { Name = UniqueName("Team") });

            renamed.Name.ShouldNotBe(first.Name);
            renamed.Id.ShouldBe(first.Id);
        }
    }

    [Fact]
    public async Task Membership_Checks_The_Targets_Binding_Before_The_Targets_Role()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var unbound = await CreateUserAsync(MunicipalityRoleNames.Employee);

        var neighbour = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, neighbour, tree.ThirdMunicipality);

        var wrongRole = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, wrongRole, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var noBranch = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = team.Id,
                    EmployeeId = unbound.Id
                }));

            noBranch.Code.ShouldBe(MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);

            /* Bound, but to another municipality: the team cannot reach across branches. */
            var otherBranch = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = team.Id,
                    EmployeeId = neighbour.Id
                }));

            otherBranch.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamMunicipalityMismatch);

            var roleMismatch = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = team.Id,
                    EmployeeId = wrongRole.Id
                }));

            roleMismatch.Code.ShouldBe(MunicipalityDomainErrorCodes.UserRoleTeamRoleMismatch);

            var supervisorRoleMismatch = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
                {
                    TeamId = team.Id,
                    SupervisorId = wrongRole.Id
                }));

            supervisorRoleMismatch.Code.ShouldBe(MunicipalityDomainErrorCodes.UserRoleTeamRoleMismatch);
        }
    }

    [Fact]
    public async Task A_Member_Is_Recorded_As_Added_By_The_Caller_Not_By_A_Client_Value()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);

        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);

        using (ActAs(officer))
        {
            var added = await Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employee.Id
            });

            added.AssignedBy.ShouldBe(officer.Id);
            added.TeamId.ShouldBe(team.Id);
            added.UserId.ShouldBe(employee.Id);

            var supervised = await Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
            {
                TeamId = team.Id,
                SupervisorId = supervisor.Id
            });

            supervised.AssignedBy.ShouldBe(officer.Id);
            supervised.UserId.ShouldBe(supervisor.Id);
        }
    }

    [Fact]
    public async Task Adding_An_Employee_Who_Already_Has_A_Team_Is_A_Transfer_Not_An_Add()
    {
        var tree = await CreateTreeAsync();

        var first = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var second = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);
        await AddEmployeeAsync(tree, first, employee);

        using (ActAs(tree.SuperAdmin))
        {
            var conflict = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = second.Id,
                    EmployeeId = employee.Id
                }));

            conflict.Code.ShouldBe(MunicipalityDomainErrorCodes.EmployeeAlreadyAssignedToTeam);

            /* Adding to the team they are already in is an idempotent read. */
            var again = await Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
            {
                TeamId = first.Id,
                EmployeeId = employee.Id
            });

            again.UserId.ShouldBe(employee.Id);
        }
    }

    [Fact]
    public async Task Removing_And_Rejoining_Leave_The_History_Behind()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);

        var assignment = await AddEmployeeAsync(tree, team, employee);

        using (ActAs(employee))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, team.Id);
        }

        using (ActAs(tree.SuperAdmin))
        {
            await Teams.RemoveEmployeeFromTeamAsync(new RemoveEmployeeFromTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employee.Id
            });

            var gone = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveEmployeeFromTeamAsync(new RemoveEmployeeFromTeamDto
                {
                    TeamId = team.Id,
                    EmployeeId = employee.Id
                }));

            gone.Code.ShouldBe(MunicipalityDomainErrorCodes.EmployeeNotInTeam);

            using (ActAs(employee))
            {
                /* Out of the team is out of the team's visibility. */
                (await Scope.ResolveAsync()).TeamIds.ShouldBeEmpty();
            }

            var rejoined = await Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employee.Id
            });

            /* A new row, not the old one reopened. */
            rejoined.Id.ShouldNotBe(assignment.Id);
        }

        using (ActAs(employee))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, team.Id);
        }
    }

    [Fact]
    public async Task A_Deactivated_Team_Takes_No_New_Members()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var otherTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);

        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);

        await AddEmployeeAsync(tree, otherTeam, employee);

        using (ActAs(tree.SuperAdmin))
        {
            await Teams.SetIsActiveAsync(team.Id, new SetTeamIsActiveDto { IsActive = false });

            /* The team's own state is checked before the membership rules, so a deactivated team
             * refuses every kind of arrival. */
            var add = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
                {
                    TeamId = team.Id,
                    EmployeeId = employee.Id
                }));

            add.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamInactive);

            var supervisorRefused = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
                {
                    TeamId = team.Id,
                    SupervisorId = supervisor.Id
                }));

            supervisorRefused.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamInactive);

            var transferRefused = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.TransferEmployeeAsync(new TransferEmployeeDto
                {
                    EmployeeId = employee.Id,
                    TargetTeamId = team.Id
                }));

            transferRefused.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamInactive);

            /* Removal is not an arrival: the existing member can always be taken out. */
            await Teams.RemoveEmployeeFromTeamAsync(new RemoveEmployeeFromTeamDto
            {
                TeamId = otherTeam.Id,
                EmployeeId = employee.Id
            });

            var reactivated = await Teams.SetIsActiveAsync(team.Id, new SetTeamIsActiveDto { IsActive = true });

            reactivated.IsActive.ShouldBeTrue();

            await Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employee.Id
            });
        }
    }

    [Fact]
    public async Task A_Transfer_Stays_Inside_The_Municipality()
    {
        var tree = await CreateTreeAsync();

        var firstTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var secondTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var foreignTeam = await CreateTeamAsync(tree, tree.ThirdMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);
        await AddEmployeeAsync(tree, firstTeam, employee);

        var outsider = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, outsider, tree.ThirdMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            /* Already there, so nothing moves. */
            var same = await Teams.TransferEmployeeAsync(new TransferEmployeeDto
            {
                EmployeeId = employee.Id,
                TargetTeamId = firstTeam.Id
            });

            same.TeamId.ShouldBe(firstTeam.Id);

            var moved = await Teams.TransferEmployeeAsync(new TransferEmployeeDto
            {
                EmployeeId = employee.Id,
                TargetTeamId = secondTeam.Id
            });

            moved.TeamId.ShouldBe(secondTeam.Id);
            moved.UserId.ShouldBe(employee.Id);

            var acrossBranches = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.TransferEmployeeAsync(new TransferEmployeeDto
                {
                    EmployeeId = employee.Id,
                    TargetTeamId = foreignTeam.Id
                }));

            acrossBranches.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamMunicipalityMismatch);

            var nobodyToMove = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.TransferEmployeeAsync(new TransferEmployeeDto
                {
                    EmployeeId = outsider.Id,
                    TargetTeamId = secondTeam.Id
                }));

            nobodyToMove.Code.ShouldBe(MunicipalityDomainErrorCodes.EmployeeNotAssignedToAnyTeam);
        }
    }

    [Fact]
    public async Task A_Transfer_Needs_Both_Teams_Visible()
    {
        var tree = await CreateTreeAsync();

        var sourceTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var targetTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var employee = await CreateUserAsync(MunicipalityRoleNames.Employee);
        await BindAsync(tree, employee, tree.FirstMunicipality);
        await AddEmployeeAsync(tree, sourceTeam, employee);

        /* A supervisor of the target team shares the municipality but not the team the employee is
         * leaving, so the move would pull someone out of a team that supervisor cannot see. */
        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);
        await AssignSupervisorAsync(tree, targetTeam, supervisor);

        using (ActAs(supervisor))
        {
            var blocked = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.TransferEmployeeAsync(new TransferEmployeeDto
                {
                    EmployeeId = employee.Id,
                    TargetTeamId = targetTeam.Id
                }));

            blocked.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);

            /* The officer of the municipality sees both teams and can make the move. */
        }

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        using (ActAs(officer))
        {
            var moved = await Teams.TransferEmployeeAsync(new TransferEmployeeDto
            {
                EmployeeId = employee.Id,
                TargetTeamId = targetTeam.Id
            });

            moved.TeamId.ShouldBe(targetTeam.Id);
        }
    }

    [Fact]
    public async Task The_Team_List_Filters_Inside_The_Callsers_Scope()
    {
        var tree = await CreateTreeAsync();

        var first = await CreateTeamAsync(tree, tree.FirstMunicipality, prefix: "Roads");
        var second = await CreateTeamAsync(tree, tree.FirstMunicipality, prefix: "Drains");
        var foreign = await CreateTeamAsync(tree, tree.ThirdMunicipality, prefix: "Roads");

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var byMunicipality = await Teams.GetListAsync(new GetTeamsInput
            {
                MunicipalityId = tree.FirstMunicipality.Id,
                MaxResultCount = 100
            });

            ShouldBeTheSameSet(byMunicipality.Items.Select(x => x.Id), first.Id, second.Id);

            /* The prefix is a substring match, so both Roads teams answer. */
            var byName = await Teams.GetListAsync(new GetTeamsInput { Name = "Roads", MaxResultCount = 100 });

            byName.Items.ShouldContain(x => x.Id == first.Id);
            byName.Items.ShouldContain(x => x.Id == foreign.Id);
            byName.Items.ShouldNotContain(x => x.Id == second.Id);

            await Teams.SetIsActiveAsync(second.Id, new SetTeamIsActiveDto { IsActive = false });

            var activeOnly = await Teams.GetListAsync(new GetTeamsInput
            {
                MunicipalityId = tree.FirstMunicipality.Id,
                IsActive = true,
                MaxResultCount = 100
            });

            ShouldBeTheSameSet(activeOnly.Items.Select(x => x.Id), first.Id);

            var firstPage = await Teams.GetListAsync(new GetTeamsInput
            {
                MunicipalityId = tree.FirstMunicipality.Id,
                MaxResultCount = 1
            });

            firstPage.TotalCount.ShouldBe(2);
            firstPage.Items.Count.ShouldBe(1);
        }

        using (ActAs(officer))
        {
            var mine = await Teams.GetListAsync(new GetTeamsInput { MaxResultCount = 100 });

            ShouldBeTheSameSet(mine.Items.Select(x => x.Id), first.Id, second.Id);

            /* The filter cannot widen the scope: asking for the other municipality names a branch the
             * caller does not reach, and the answer is an empty page, not the other teams. */
            var notYours = await Teams.GetListAsync(new GetTeamsInput
            {
                MunicipalityId = tree.ThirdMunicipality.Id,
                MaxResultCount = 100
            });

            notYours.TotalCount.ShouldBe(0);
            notYours.Items.ShouldBeEmpty();

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(() => Teams.GetAsync(foreign.Id)));
        }
    }

    [Fact]
    public async Task A_Supervisor_Is_Never_Taken_From_Their_Team_As_A_Side_Effect()
    {
        var tree = await CreateTreeAsync();

        var ledTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var otherTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);

        var original = await AssignSupervisorAsync(tree, ledTeam, supervisor);

        using (ActAs(tree.SuperAdmin))
        {
            var refused = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
                {
                    TeamId = otherTeam.Id,
                    SupervisorId = supervisor.Id
                }));

            refused.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorAlreadyAssignedToTeam);

            /* The refusal changed nothing on either team. */
            (await Teams.GetMembersAsync(ledTeam.Id, new GetTeamMembersInput())).Supervisor!.Id.ShouldBe(original.Id);
            (await Teams.GetMembersAsync(otherTeam.Id, new GetTeamMembersInput())).Supervisor.ShouldBeNull();
        }

        using (ActAs(supervisor))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, ledTeam.Id);
        }

        using (ActAs(tree.SuperAdmin))
        {
            await Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
            {
                TeamId = ledTeam.Id,
                SupervisorId = supervisor.Id
            });

            var gone = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = ledTeam.Id,
                    SupervisorId = supervisor.Id
                }));

            gone.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);

            (await Teams.GetMembersAsync(ledTeam.Id, new GetTeamMembersInput())).Supervisor.ShouldBeNull();

            /* Removed explicitly, the supervisor is free to lead the other team. */
            var moved = await Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
            {
                TeamId = otherTeam.Id,
                SupervisorId = supervisor.Id
            });

            moved.TeamId.ShouldBe(otherTeam.Id);
            moved.Id.ShouldNotBe(original.Id);
        }

        using (ActAs(supervisor))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).TeamIds, otherTeam.Id);
        }
    }

    [Fact]
    public async Task Removing_A_Supervisor_Names_The_Current_One()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var current = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, current, tree.FirstMunicipality);

        var bystander = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, bystander, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var nobodyYet = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = team.Id,
                    SupervisorId = current.Id
                }));

            nobodyYet.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);
        }

        await AssignSupervisorAsync(tree, team, current);

        using (ActAs(tree.SuperAdmin))
        {
            var wrongPerson = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = team.Id,
                    SupervisorId = bystander.Id
                }));

            wrongPerson.Code.ShouldBe(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam);

            (await Teams.GetMembersAsync(team.Id, new GetTeamMembersInput())).Supervisor!.UserId.ShouldBe(current.Id);
        }
    }

    [Fact]
    public async Task Team_Members_Show_The_Current_Supervisor_And_A_Stable_Page_Of_Current_Employees()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);

        var employees = new TestUser[4];

        for (var i = 0; i < employees.Length; i++)
        {
            employees[i] = await CreateUserAsync(MunicipalityRoleNames.Employee);
            await BindAsync(tree, employees[i], tree.FirstMunicipality);
            await AddEmployeeAsync(tree, team, employees[i]);
        }

        await AssignSupervisorAsync(tree, team, supervisor);

        using (ActAs(tree.SuperAdmin))
        {
            /* A former member is history, not a member. */
            await Teams.RemoveEmployeeFromTeamAsync(new RemoveEmployeeFromTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employees[1].Id
            });
        }

        /* A member whose account was deleted must not break the whole answer. */
        var identityUserManager = GetRequiredService<IdentityUserManager>();

        await WithUnitOfWorkAsync(async () =>
        {
            var deleted = await identityUserManager.GetByIdAsync(employees[3].Id);
            (await identityUserManager.DeleteAsync(deleted)).CheckErrors();
        });

        using (ActAs(tree.SuperAdmin))
        {
            var all = await Teams.GetMembersAsync(team.Id, new GetTeamMembersInput { MaxResultCount = 100 });

            all.TeamId.ShouldBe(team.Id);
            all.EmployeeCount.ShouldBe(3);
            all.Employees.Select(x => x.UserId).ToArray()
                .ShouldBe(new[] { employees[0].Id, employees[2].Id, employees[3].Id });

            all.Supervisor.ShouldNotBeNull();
            all.Supervisor.UserId.ShouldBe(supervisor.Id);
            all.Supervisor.UserName.ShouldBe(supervisor.UserName);
            all.Supervisor.AssignedBy.ShouldBe(tree.SuperAdmin.Id);

            var first = all.Employees[0];
            first.UserName.ShouldBe(employees[0].UserName);
            first.Email.ShouldBe($"{employees[0].UserName}@example.invalid");

            var orphan = all.Employees[2];
            orphan.UserId.ShouldBe(employees[3].Id);
            orphan.UserName.ShouldBeNull();
            orphan.Name.ShouldBeNull();
            orphan.Surname.ShouldBeNull();
            orphan.Email.ShouldBeNull();

            /* Pages are cut from the same order, so walking them yields every member exactly once. */
            var pageOne = await Teams.GetMembersAsync(team.Id, new GetTeamMembersInput { MaxResultCount = 2 });
            var pageTwo = await Teams.GetMembersAsync(
                team.Id,
                new GetTeamMembersInput { MaxResultCount = 2, SkipCount = 2 });

            pageOne.EmployeeCount.ShouldBe(3);
            pageTwo.EmployeeCount.ShouldBe(3);
            pageOne.Employees.Concat(pageTwo.Employees).Select(x => x.UserId).ToArray()
                .ShouldBe(all.Employees.Select(x => x.UserId).ToArray());

            /* The supervisor is not paged; every page carries it. */
            pageTwo.Supervisor!.UserId.ShouldBe(supervisor.Id);
        }

        var emptyTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var empty = await Teams.GetMembersAsync(emptyTeam.Id, new GetTeamMembersInput());

            empty.Supervisor.ShouldBeNull();
            empty.Employees.ShouldBeEmpty();
            empty.EmployeeCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task The_New_Team_Endpoints_Answer_Hidden_Like_Missing()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var ownTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var hiddenTeam = await CreateTeamAsync(tree, tree.ThirdMunicipality);

        var foreignSupervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, foreignSupervisor, tree.ThirdMunicipality);
        await AssignSupervisorAsync(tree, hiddenTeam, foreignSupervisor);

        using (ActAs(officer))
        {
            var missingMembers = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetMembersAsync(Guid.NewGuid(), new GetTeamMembersInput()));

            var hiddenMembers = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.GetMembersAsync(hiddenTeam.Id, new GetTeamMembersInput()));

            ShouldBeNotFound(hiddenMembers);
            hiddenMembers.Code.ShouldBe(missingMembers.Code);
            hiddenMembers.Message.ShouldBe(missingMembers.Message);

            var missingTeam = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = Guid.NewGuid(),
                    SupervisorId = foreignSupervisor.Id
                }));

            var hiddenRemoval = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = hiddenTeam.Id,
                    SupervisorId = foreignSupervisor.Id
                }));

            ShouldBeNotFound(hiddenRemoval);
            hiddenRemoval.Message.ShouldBe(missingTeam.Message);

            /* On the officer's own team, a supervisor from another branch reads as an unknown user, not
             * as "not the supervisor here", which would confirm the account exists. */
            var hiddenUser = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = ownTeam.Id,
                    SupervisorId = foreignSupervisor.Id
                }));

            var unknownUser = await Should.ThrowAsync<UserFriendlyException>(
                () => Teams.RemoveSupervisorFromTeamAsync(new RemoveSupervisorFromTeamDto
                {
                    TeamId = ownTeam.Id,
                    SupervisorId = Guid.NewGuid()
                }));

            ShouldBeNotFound(hiddenUser);
            hiddenUser.Message.ShouldBe(unknownUser.Message);
        }

        using (ActAs(tree.SuperAdmin))
        {
            /* The hidden team was never touched. */
            (await Teams.GetMembersAsync(hiddenTeam.Id, new GetTeamMembersInput())).Supervisor!.UserId
                .ShouldBe(foreignSupervisor.Id);
        }
    }
}
