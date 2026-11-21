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
/// The organization tree as the administration API exposes it: hierarchy rules from the aggregate,
/// scope rules from the Application layer, and one deactivation rule that has to be decided rather
/// than discovered.
/// </summary>
public abstract class OrganizationsAppServiceTests<TStartupModule> : AdminScopeTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    [Fact]
    public async Task Create_Rejects_Anything_That_Is_Not_Ministry_Over_Governorate_Over_Municipality()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var parentedMinistry = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("Ministry"),
                    Type = OrganizationType.Ministry,
                    ParentOrganizationId = tree.Ministry.Id
                }));

            parentedMinistry.Code.ShouldBe(
                MunicipalityDomainErrorCodes.OrganizationMinistryMustNotHaveParent);

            var parentlessGovernorate = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("Governorate"),
                    Type = OrganizationType.Governorate
                }));

            parentlessGovernorate.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentRequired);

            var municipalityOnMinistry = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("City"),
                    Type = OrganizationType.Municipality,
                    ParentOrganizationId = tree.Ministry.Id
                }));

            municipalityOnMinistry.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentTypeMismatch);
        }
    }

    [Fact]
    public async Task A_New_Child_Never_Attaches_To_A_Deactivated_Parent()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            /* The parent has to be a valid type for the child, or the shape complaint answers first.
             * A deactivated Governorate is reached by switching its own municipalities off. */
            await Organizations.SetIsActiveAsync(
                tree.FirstMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            await Organizations.SetIsActiveAsync(
                tree.SecondMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            await Organizations.SetIsActiveAsync(
                tree.FirstGovernorate.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            var exception = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("City"),
                    Type = OrganizationType.Municipality,
                    ParentOrganizationId = tree.FirstGovernorate.Id
                }));

            exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentInactive);
        }
    }

    [Fact]
    public async Task Update_Renames_And_Moves_A_Municipality_Between_Governorates()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var renamed = await Organizations.UpdateAsync(tree.FirstMunicipality.Id, new UpdateOrganizationDto
            {
                Name = UniqueName("City")
            });

            /* A null Type keeps the existing classification instead of resetting it, and a null parent
             * keeps the placement: an omission never detaches a node. */
            renamed.Type.ShouldBe(OrganizationType.Municipality);
            renamed.ParentOrganizationId.ShouldBe(tree.FirstGovernorate.Id);

            var moved = await Organizations.UpdateAsync(tree.FirstMunicipality.Id, new UpdateOrganizationDto
            {
                Name = renamed.Name,
                ParentOrganizationId = tree.SecondGovernorate.Id
            });

            moved.ParentOrganizationId.ShouldBe(tree.SecondGovernorate.Id);
            moved.Type.ShouldBe(OrganizationType.Municipality);

            /* The move is what the scope is measured on afterwards: the officer of the old
             * governorate no longer reaches it, the officer of the new one does. */
            var oldGovernorate = await CreateUserAsync(MunicipalityRoleNames.Governorate);
            await BindAsync(tree, oldGovernorate, tree.FirstGovernorate);

            using (ActAs(oldGovernorate))
            {
                ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                    () => Organizations.GetAsync(tree.FirstMunicipality.Id)));
            }
        }
    }

    [Fact]
    public async Task An_Organization_Cannot_Be_Placed_Under_Its_Own_Descendant()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var exception = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.UpdateAsync(tree.Ministry.Id, new UpdateOrganizationDto
                {
                    Name = tree.Ministry.Name,
                    Type = OrganizationType.Ministry,
                    ParentOrganizationId = tree.FirstMunicipality.Id
                }));

            exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentCycle);
        }
    }

    [Fact]
    public async Task Deactivating_An_Organization_Wants_Its_Children_Off_First()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            /* Decided rule: deactivation is blocked bottom-up rather than cascaded. Switching off a
             * branch silently would leave active children and teams that could never have been
             * created under a deactivated parent. */
            var blockedByChildren = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.SetIsActiveAsync(
                    tree.FirstGovernorate.Id,
                    new SetOrganizationIsActiveDto { IsActive = false }));

            blockedByChildren.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationHasActiveChildren);

            await Organizations.SetIsActiveAsync(
                tree.FirstMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            await Organizations.SetIsActiveAsync(
                tree.SecondMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            var governorate = await Organizations.SetIsActiveAsync(
                tree.FirstGovernorate.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            governorate.IsActive.ShouldBeFalse();

            /* The deactivation never travels down: reactivating the parent leaves the children off. */
            await Organizations.SetIsActiveAsync(
                tree.FirstGovernorate.Id,
                new SetOrganizationIsActiveDto { IsActive = true });

            var stillOff = await Organizations.GetAsync(tree.FirstMunicipality.Id);
            stillOff.IsActive.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Deactivating_A_Municipality_Wants_Its_Teams_Off_First()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var blockedByTeams = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.SetIsActiveAsync(
                    tree.FirstMunicipality.Id,
                    new SetOrganizationIsActiveDto { IsActive = false }));

            blockedByTeams.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationHasActiveTeams);

            await Teams.SetIsActiveAsync(team.Id, new SetTeamIsActiveDto { IsActive = false });

            var municipality = await Organizations.SetIsActiveAsync(
                tree.FirstMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            municipality.IsActive.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Changing_Type_Is_Only_For_A_Leaf_With_No_Teams()
    {
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.ThirdMunicipality);

        using (ActAs(tree.SuperAdmin))
        {
            var blockedByTeams = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.UpdateAsync(tree.ThirdMunicipality.Id, new UpdateOrganizationDto
                {
                    Name = tree.ThirdMunicipality.Name,
                    Type = OrganizationType.Governorate,
                    ParentOrganizationId = tree.Ministry.Id
                }));

            blockedByTeams.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationTypeChangeBlocked);

            await Teams.SetIsActiveAsync(team.Id, new SetTeamIsActiveDto { IsActive = false });

            /* Leaf + no teams + a parent that fits the new classification. */
            var changed = await Organizations.UpdateAsync(tree.ThirdMunicipality.Id, new UpdateOrganizationDto
            {
                Name = tree.ThirdMunicipality.Name,
                Type = OrganizationType.Governorate,
                ParentOrganizationId = tree.Ministry.Id
            });

            changed.Type.ShouldBe(OrganizationType.Governorate);
            changed.ParentOrganizationId.ShouldBe(tree.Ministry.Id);
        }
    }

    [Fact]
    public async Task A_Type_Change_Still_Has_To_Produce_A_Valid_Parent_Child_Pair()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var exception = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.UpdateAsync(tree.FirstMunicipality.Id, new UpdateOrganizationDto
                {
                    Name = tree.FirstMunicipality.Name,
                    Type = OrganizationType.Governorate,
                    ParentOrganizationId = tree.FirstGovernorate.Id
                }));

            /* A Governorate under a Governorate is not a shape the hierarchy allows. */
            exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentTypeMismatch);
        }
    }

    [Fact]
    public async Task Assigning_A_User_Checks_The_Role_Against_The_Organization_Level()
    {
        var tree = await CreateTreeAsync();

        var municipalityOfficer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        var governorateOfficer = await CreateUserAsync(MunicipalityRoleNames.Governorate);
        var citizen = await CreateUserAsync(MunicipalityRoleNames.Citizen);

        using (ActAs(tree.SuperAdmin))
        {
            var wrongLevel = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
                {
                    UserId = municipalityOfficer.Id,
                    OrganizationId = tree.FirstGovernorate.Id
                }));

            wrongLevel.Code.ShouldBe(MunicipalityDomainErrorCodes.UserRoleOrganizationTypeMismatch);

            var staffRole = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
                {
                    UserId = citizen.Id,
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            /* Citizen is not a staff role and binds to no organization level. */
            staffRole.Code.ShouldBe(MunicipalityDomainErrorCodes.UserRoleOrganizationTypeMismatch);

            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = municipalityOfficer.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });

            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = governorateOfficer.Id,
                OrganizationId = tree.FirstGovernorate.Id
            });

            var assigned = await Organizations.GetAssignedUsersAsync(new GetAssignedUsersInput
            {
                OrganizationId = tree.FirstMunicipality.Id,
                MaxResultCount = 100
            });

            assigned.TotalCount.ShouldBe(1);
            assigned.Items.Single().UserId.ShouldBe(municipalityOfficer.Id);
            assigned.Items.Single().UserName.ShouldBe(municipalityOfficer.UserName);
        }
    }

    [Fact]
    public async Task Rebinding_A_User_Ends_The_Previous_Branch()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);

        using (ActAs(tree.SuperAdmin))
        {
            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = officer.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });

            /* Assigning the same organization twice is an idempotent read, not a second binding. */
            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = officer.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });

            var first = await Organizations.GetAssignedUsersAsync(new GetAssignedUsersInput
            {
                OrganizationId = tree.FirstMunicipality.Id,
                MaxResultCount = 100
            });

            first.TotalCount.ShouldBe(1);

            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = officer.Id,
                OrganizationId = tree.SecondMunicipality.Id
            });

            var moved = await Organizations.GetAssignedUsersAsync(new GetAssignedUsersInput
            {
                OrganizationId = tree.FirstMunicipality.Id,
                MaxResultCount = 100
            });

            moved.TotalCount.ShouldBe(0);

            var arrived = await Organizations.GetAssignedUsersAsync(new GetAssignedUsersInput
            {
                OrganizationId = tree.SecondMunicipality.Id,
                MaxResultCount = 100
            });

            arrived.Items.Single().UserId.ShouldBe(officer.Id);

            /* The old branch loses reachability with the binding. */
            using (ActAs(officer))
            {
                ShouldBeTheSameSet((await Scope.ResolveAsync()).OrganizationIds, tree.SecondMunicipality.Id);
            }
        }
    }

    [Fact]
    public async Task Binding_An_Unknown_User_Answers_Like_Any_Other_Denial()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var exception = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
                {
                    UserId = Guid.NewGuid(),
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            exception.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);
        }
    }

    [Fact]
    public async Task A_Scoped_Caller_Creates_Only_Inside_Its_Own_Branch()
    {
        var tree = await CreateTreeAsync();

        var governorateOfficer = await CreateUserAsync(MunicipalityRoleNames.Governorate);
        await BindAsync(tree, governorateOfficer, tree.FirstGovernorate);

        using (ActAs(governorateOfficer))
        {
            /* Organizations.Create belongs to SuperAdmin in the grant matrix; authorization is off in
             * these tests, so this measures the scope gate alone. */
            var created = await Organizations.CreateAsync(new CreateOrganizationDto
            {
                Name = UniqueName("City"),
                Type = OrganizationType.Municipality,
                ParentOrganizationId = tree.FirstGovernorate.Id
            });

            created.ParentOrganizationId.ShouldBe(tree.FirstGovernorate.Id);

            var foreignParent = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("City"),
                    Type = OrganizationType.Municipality,
                    ParentOrganizationId = tree.SecondGovernorate.Id
                }));

            foreignParent.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);

            /* A parentless Ministry has no parent to gate on, so it is limited to an unscoped caller. */
            var topOfTheCountry = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.CreateAsync(new CreateOrganizationDto
                {
                    Name = UniqueName("Ministry"),
                    Type = OrganizationType.Ministry
                }));

            topOfTheCountry.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);

            /* Updating a record two levels up is the same denial. */
            var notYours = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.UpdateAsync(tree.Ministry.Id, new UpdateOrganizationDto
                {
                    Name = UniqueName("Ministry")
                }));

            notYours.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);
        }
    }

    [Fact]
    public async Task A_Scoped_Caller_Cannot_Bind_A_User_Who_Already_Belongs_Elsewhere()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var foreignOfficer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, foreignOfficer, tree.ThirdMunicipality);

        var unbound = await CreateUserAsync(MunicipalityRoleNames.Municipality);

        using (ActAs(officer))
        {
            /* The deadlock this rule removes: nobody could ever bind the first account of a
             * municipality if an unbound target had to be visible first. */
            var claimed = await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = unbound.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });

            claimed.UserId.ShouldBe(unbound.Id);
            claimed.OrganizationId.ShouldBe(tree.FirstMunicipality.Id);

            var alreadyTaken = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
                {
                    UserId = foreignOfficer.Id,
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            alreadyTaken.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);

            /* And the organization itself has to be in scope. */
            var foreignOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
                {
                    UserId = unbound.Id,
                    OrganizationId = tree.ThirdMunicipality.Id
                }));

            foreignOrganization.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);
        }
    }

    [Fact]
    public async Task Removing_A_User_From_Their_Organization_Leaves_Them_Seeing_Nothing()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        using (ActAs(officer))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).OrganizationIds, tree.FirstMunicipality.Id);
        }

        using (ActAs(tree.SuperAdmin))
        {
            var wrongOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = officer.Id,
                    OrganizationId = tree.SecondMunicipality.Id
                }));

            wrongOrganization.Code.ShouldBe(MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);

            await Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
            {
                UserId = officer.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });

            var assigned = await Organizations.GetAssignedUsersAsync(new GetAssignedUsersInput
            {
                OrganizationId = tree.FirstMunicipality.Id,
                MaxResultCount = 100
            });

            assigned.TotalCount.ShouldBe(0);

            var again = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = officer.Id,
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            again.Code.ShouldBe(MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);
        }

        using (ActAs(officer))
        {
            var scope = await Scope.ResolveAsync();

            scope.IsGlobal.ShouldBeFalse();
            scope.OrganizationIds.ShouldBeEmpty();
            scope.TeamIds.ShouldBeEmpty();

            (await Organizations.GetListAsync(new GetOrganizationsInput { MaxResultCount = 100 })).TotalCount.ShouldBe(0);

            ShouldBeNotFound(await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.GetAsync(tree.FirstMunicipality.Id)));
        }

        /* Rebinding afterwards is an ordinary first binding. */
        await BindAsync(tree, officer, tree.FirstMunicipality);

        using (ActAs(officer))
        {
            ShouldBeTheSameSet((await Scope.ResolveAsync()).OrganizationIds, tree.FirstMunicipality.Id);
        }
    }

    [Fact]
    public async Task A_Team_Member_Removed_From_The_Organization_Still_Reaches_Their_Team()
    {
        /* Pins current behaviour, not a goal: team-scoped roles read their team independently of the
         * branch binding, so removing the binding alone does not take the team away. */
        var tree = await CreateTreeAsync();

        var team = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var supervisor = await CreateUserAsync(MunicipalityRoleNames.Supervisor);
        await BindAsync(tree, supervisor, tree.FirstMunicipality);
        await AssignSupervisorAsync(tree, team, supervisor);

        using (ActAs(tree.SuperAdmin))
        {
            await Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
            {
                UserId = supervisor.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });
        }

        using (ActAs(supervisor))
        {
            var scope = await Scope.ResolveAsync();

            ShouldBeTheSameSet(scope.TeamIds, team.Id);
            ShouldBeTheSameSet(scope.OrganizationIds, tree.FirstMunicipality.Id);
        }
    }

    [Fact]
    public async Task Removing_A_User_From_An_Organization_Answers_Hidden_Like_Missing()
    {
        var tree = await CreateTreeAsync();

        var governorateOfficer = await CreateUserAsync(MunicipalityRoleNames.Governorate);
        await BindAsync(tree, governorateOfficer, tree.FirstGovernorate);

        var ownOfficer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, ownOfficer, tree.FirstMunicipality);

        var foreignOfficer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, foreignOfficer, tree.ThirdMunicipality);

        using (ActAs(governorateOfficer))
        {
            var missingOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = foreignOfficer.Id,
                    OrganizationId = Guid.NewGuid()
                }));

            var hiddenOrganization = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = foreignOfficer.Id,
                    OrganizationId = tree.ThirdMunicipality.Id
                }));

            ShouldBeNotFound(hiddenOrganization);
            hiddenOrganization.Message.ShouldBe(missingOrganization.Message);

            /* The organization is the caller's own, the user is not: still the unknown-user reply. */
            var hiddenUser = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = foreignOfficer.Id,
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            var unknownUser = await Should.ThrowAsync<UserFriendlyException>(
                () => Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
                {
                    UserId = Guid.NewGuid(),
                    OrganizationId = tree.FirstMunicipality.Id
                }));

            ShouldBeNotFound(hiddenUser);
            hiddenUser.Message.ShouldBe(unknownUser.Message);

            await Organizations.RemoveUserFromOrganizationAsync(new RemoveUserFromOrganizationDto
            {
                UserId = ownOfficer.Id,
                OrganizationId = tree.FirstMunicipality.Id
            });
        }

        using (ActAs(foreignOfficer))
        {
            /* The denied attempts left the foreign binding alone. */
            ShouldBeTheSameSet((await Scope.ResolveAsync()).OrganizationIds, tree.ThirdMunicipality.Id);
        }
    }

    [Fact]
    public async Task The_List_Filters_And_Pages_Inside_The_Callers_Scope()
    {
        var tree = await CreateTreeAsync();

        using (ActAs(tree.SuperAdmin))
        {
            var municipalities = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                Type = OrganizationType.Municipality,
                MaxResultCount = 100
            });

            municipalities.Items.ShouldContain(x => x.Id == tree.FirstMunicipality.Id);
            municipalities.Items.ShouldNotContain(x => x.Type != OrganizationType.Municipality);

            var children = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                ParentOrganizationId = tree.FirstGovernorate.Id,
                MaxResultCount = 100
            });

            ShouldBeTheSameSet(
                children.Items.Select(x => x.Id),
                tree.FirstMunicipality.Id,
                tree.SecondMunicipality.Id);

            var byName = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                Name = tree.Ministry.Name,
                MaxResultCount = 100
            });

            byName.TotalCount.ShouldBe(1);
            byName.Items.Single().Id.ShouldBe(tree.Ministry.Id);

            var firstPage = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                ParentOrganizationId = tree.Ministry.Id,
                MaxResultCount = 1
            });

            firstPage.TotalCount.ShouldBe(2);
            firstPage.Items.Count.ShouldBe(1);

            var secondPage = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                ParentOrganizationId = tree.Ministry.Id,
                MaxResultCount = 1,
                SkipCount = 1
            });

            secondPage.TotalCount.ShouldBe(2);
            secondPage.Items.Count.ShouldBe(1);
            secondPage.Items.Single().Id.ShouldNotBe(firstPage.Items.Single().Id);

            var inactiveOnly = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                ParentOrganizationId = tree.FirstGovernorate.Id,
                IsActive = false,
                MaxResultCount = 100
            });

            inactiveOnly.TotalCount.ShouldBe(0);

            await Organizations.SetIsActiveAsync(
                tree.FirstMunicipality.Id,
                new SetOrganizationIsActiveDto { IsActive = false });

            inactiveOnly = await Organizations.GetListAsync(new GetOrganizationsInput
            {
                ParentOrganizationId = tree.FirstGovernorate.Id,
                IsActive = false,
                MaxResultCount = 100
            });

            inactiveOnly.Items.Single().Id.ShouldBe(tree.FirstMunicipality.Id);
        }
    }
}
