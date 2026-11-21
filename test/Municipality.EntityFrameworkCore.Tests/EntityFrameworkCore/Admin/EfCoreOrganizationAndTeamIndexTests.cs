using System;
using System.Threading.Tasks;
using Municipality.Admin;
using Municipality.Identity;
using Municipality.Organizations;
using Municipality.Teams;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Municipality.EntityFrameworkCore.Admin;

/// <summary>
/// The database-level guarantees that back the domain rules. Each of these inserts goes straight
/// through a repository, so nothing but the filtered unique index stands in the way - which is what
/// makes them safe under concurrency and what makes a soft-deleted or ended row release its slot.
/// </summary>
[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreOrganizationAndTeamIndexTests : AdminScopeTestBase<MunicipalityEntityFrameworkCoreTestModule>
{
    private static readonly Guid ActorId = Guid.NewGuid();

    /* A rejected flush poisons its unit of work, so every conflicting insert gets a unit of work of
     * its own and the expectation is measured on that whole unit of work rather than on the
     * repository call. The provider names the violated index on the inner exception; the wrapper only
     * says that saving failed, which any other persistence error would say too. */
    private static async Task ShouldNotFlushAsync(Func<Task> unitOfWork)
    {
        var exception = await Should.ThrowAsync<DbUpdateException>(unitOfWork);

        exception.InnerException.ShouldNotBeNull();
        exception.InnerException!.Message.ShouldContain("UNIQUE");
    }

    [Fact]
    public async Task A_Team_Name_Is_Unique_Per_Municipality_Until_The_Team_Is_Deleted()
    {
        var tree = await CreateTreeAsync();

        var name = UniqueName("Team");

        var first = await WithUnitOfWorkAsync(async () =>
        {
            var teams = GetRequiredService<ITeamRepository>();

            return await teams.InsertAsync(new Team(Guid.NewGuid(), tree.FirstMunicipality.Id, name), autoSave: true);
        });

        await ShouldNotFlushAsync(() => WithUnitOfWorkAsync(async () =>
        {
            var teams = GetRequiredService<ITeamRepository>();

            await teams.InsertAsync(new Team(Guid.NewGuid(), tree.FirstMunicipality.Id, name), autoSave: false);
        }));

        /* The same name under another municipality is a different team. */
        var elsewhere = await WithUnitOfWorkAsync(async () =>
        {
            var teams = GetRequiredService<ITeamRepository>();

            return await teams.InsertAsync(new Team(Guid.NewGuid(), tree.ThirdMunicipality.Id, name), autoSave: true);
        });

        elsewhere.Id.ShouldNotBe(first.Id);

        /* Deleting frees the name, because the index only covers rows that are not deleted. */
        await WithUnitOfWorkAsync(async () =>
        {
            var teams = GetRequiredService<ITeamRepository>();

            await teams.DeleteAsync(first.Id, autoSave: true);
        });

        var reused = await WithUnitOfWorkAsync(async () =>
        {
            var teams = GetRequiredService<ITeamRepository>();

            return await teams.InsertAsync(new Team(Guid.NewGuid(), tree.FirstMunicipality.Id, name), autoSave: true);
        });

        reused.Name.ShouldBe(name);
    }

    [Fact]
    public async Task An_Employee_Holds_At_Most_One_Current_Team_Slot()
    {
        var tree = await CreateTreeAsync();

        var firstTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var secondTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var employee = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await ShouldNotFlushAsync(() => WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<IEmployeeTeamAssignmentRepository>();

            await assignments.InsertAsync(
                new EmployeeTeamAssignment(Guid.NewGuid(), employee, firstTeam.Id, ActorId, now),
                autoSave: false);

            await assignments.InsertAsync(
                new EmployeeTeamAssignment(Guid.NewGuid(), employee, secondTeam.Id, ActorId, now),
                autoSave: false);
        }));

        /* Two ended slots are history, not a conflict. */
        await WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<IEmployeeTeamAssignmentRepository>();

            var firstRow = new EmployeeTeamAssignment(Guid.NewGuid(), employee, firstTeam.Id, ActorId, now);
            firstRow.End(now.AddMinutes(1));

            var secondRow = new EmployeeTeamAssignment(Guid.NewGuid(), employee, secondTeam.Id, ActorId, now);
            secondRow.End(now.AddMinutes(2));

            await assignments.InsertAsync(firstRow, autoSave: false);
            await assignments.InsertAsync(secondRow, autoSave: true);
        });
    }

    [Fact]
    public async Task A_Team_Holds_At_Most_One_Current_Supervisor_And_A_Supervisor_One_Team()
    {
        var tree = await CreateTreeAsync();

        var firstTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);
        var secondTeam = await CreateTeamAsync(tree, tree.FirstMunicipality);

        var now = DateTime.UtcNow;

        await ShouldNotFlushAsync(() => WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<ISupervisorTeamAssignmentRepository>();

            /* One supervisor for the same team. */
            await assignments.InsertAsync(
                new SupervisorTeamAssignment(Guid.NewGuid(), Guid.NewGuid(), firstTeam.Id, ActorId, now),
                autoSave: false);

            await assignments.InsertAsync(
                new SupervisorTeamAssignment(Guid.NewGuid(), Guid.NewGuid(), firstTeam.Id, ActorId, now),
                autoSave: false);
        }));

        await ShouldNotFlushAsync(() => WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<ISupervisorTeamAssignmentRepository>();

            var supervisor = Guid.NewGuid();

            /* One team for the same supervisor. */
            await assignments.InsertAsync(
                new SupervisorTeamAssignment(Guid.NewGuid(), supervisor, firstTeam.Id, ActorId, now),
                autoSave: false);

            await assignments.InsertAsync(
                new SupervisorTeamAssignment(Guid.NewGuid(), supervisor, secondTeam.Id, ActorId, now),
                autoSave: false);
        }));
    }

    [Fact]
    public async Task A_User_Holds_At_Most_One_Current_Organization_Binding()
    {
        var tree = await CreateTreeAsync();

        var officer = await CreateUserAsync(MunicipalityRoleNames.Municipality);
        await BindAsync(tree, officer, tree.FirstMunicipality);

        var now = DateTime.UtcNow;

        /* The binding taken through the application service is already current, so a second current
         * row for the same user is the violation. */
        await ShouldNotFlushAsync(() => WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<IUserOrganizationAssignmentRepository>();

            await assignments.InsertAsync(
                new UserOrganizationAssignment(Guid.NewGuid(), officer.Id, tree.SecondMunicipality.Id, now),
                autoSave: false);
        }));
    }

    [Fact]
    public async Task A_Ended_Binding_Releases_The_Users_Slot()
    {
        var tree = await CreateTreeAsync();

        var user = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<IUserOrganizationAssignmentRepository>();

            var first = new UserOrganizationAssignment(Guid.NewGuid(), user, tree.FirstMunicipality.Id, now);
            first.End(now.AddMinutes(1));

            await assignments.InsertAsync(first, autoSave: true);
        });

        /* The old binding is history, so a fresh one for the same user fits. */
        var second = await WithUnitOfWorkAsync(async () =>
        {
            var assignments = GetRequiredService<IUserOrganizationAssignmentRepository>();

            return await assignments.InsertAsync(
                new UserOrganizationAssignment(Guid.NewGuid(), user, tree.SecondMunicipality.Id, now),
                autoSave: true);
        });

        second.IsCurrent.ShouldBeTrue();
    }
}
