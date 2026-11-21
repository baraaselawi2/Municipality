using System;
using Municipality.Organizations;
using Municipality.Teams;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Municipality.Domain.Teams;

public class TeamTests
{
    private static readonly Guid MunicipalityId = Guid.NewGuid();

    [Fact]
    public void Team_Name_Is_Required_And_Length_Bounded()
    {
        Should.Throw<ArgumentException>(
            () => new Team(Guid.NewGuid(), MunicipalityId, " "));

        Should.Throw<ArgumentException>(
            () => new Team(Guid.NewGuid(), MunicipalityId, new string('t', TeamConsts.NameMaxLength + 1)));

        var team = new Team(Guid.NewGuid(), MunicipalityId, "Road Maintenance");
        Should.Throw<ArgumentException>(() => team.ChangeName(""));
    }

    [Fact]
    public void A_Deactivated_Team_Refuses_New_Members()
    {
        var team = new Team(Guid.NewGuid(), MunicipalityId, "Drainage");

        team.Deactivate();

        var exception = Should.Throw<UserFriendlyException>(() => team.EnsureAcceptsAssignments());

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.TeamInactive);

        team.Activate();
        Should.NotThrow(() => team.EnsureAcceptsAssignments());
    }

    [Fact]
    public void An_Assignment_Can_Only_End_Once()
    {
        var now = new DateTime(2026, 10, 23, 8, 0, 0, DateTimeKind.Utc);

        var employee = new EmployeeTeamAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        employee.IsCurrent.ShouldBeTrue();
        employee.End(now.AddMinutes(5));
        employee.IsCurrent.ShouldBeFalse();

        Should.Throw<UserFriendlyException>(() => employee.End(now.AddMinutes(10)))
            .Code.ShouldBe(MunicipalityDomainErrorCodes.AssignmentAlreadyEnded);

        var supervisor = new SupervisorTeamAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        supervisor.End(now.AddMinutes(5));
        Should.Throw<UserFriendlyException>(() => supervisor.End(now.AddMinutes(10)));

        var organizationAssignment = new UserOrganizationAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        organizationAssignment.End(now.AddMinutes(5));
        Should.Throw<UserFriendlyException>(() => organizationAssignment.End(now.AddMinutes(10)));
    }
}
