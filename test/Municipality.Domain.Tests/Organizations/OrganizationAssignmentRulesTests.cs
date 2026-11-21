using System.Linq;
using Municipality.Identity;
using Municipality.Organizations;
using Shouldly;
using Xunit;

namespace Municipality.Domain.Organizations;

/* Which of the seven roles may be bound to which organization level. The rule is a plain function,
 * so it is tested without a database or a DI container. */
public class OrganizationAssignmentRulesTests
{
    [Theory]
    [InlineData(MunicipalityRoleNames.Ministry, OrganizationType.Ministry, true)]
    [InlineData(MunicipalityRoleNames.Governorate, OrganizationType.Governorate, true)]
    [InlineData(MunicipalityRoleNames.Municipality, OrganizationType.Municipality, true)]
    [InlineData(MunicipalityRoleNames.Supervisor, OrganizationType.Municipality, true)]
    [InlineData(MunicipalityRoleNames.Employee, OrganizationType.Municipality, true)]
    [InlineData(MunicipalityRoleNames.Ministry, OrganizationType.Municipality, false)]
    [InlineData(MunicipalityRoleNames.Governorate, OrganizationType.Ministry, false)]
    [InlineData(MunicipalityRoleNames.Municipality, OrganizationType.Governorate, false)]
    [InlineData(MunicipalityRoleNames.Supervisor, OrganizationType.Governorate, false)]
    [InlineData(MunicipalityRoleNames.Employee, OrganizationType.Ministry, false)]
    [InlineData(MunicipalityRoleNames.Citizen, OrganizationType.Municipality, false)]
    [InlineData(MunicipalityRoleNames.Supervisor, OrganizationType.Ministry, false)]
    [InlineData(MunicipalityRoleNames.SuperAdmin, OrganizationType.Ministry, false)]
    public void Role_Decides_The_Organization_Level_It_Can_Bind_To(
        string roleName,
        OrganizationType organizationType,
        bool expected)
    {
        OrganizationAssignmentRules
            .AllowsAssignment(new[] { roleName }, organizationType)
            .ShouldBe(expected);
    }

    [Fact]
    public void A_Team_Slot_Requests_One_Explicit_Role()
    {
        var roles = new[] { MunicipalityRoleNames.Municipality, MunicipalityRoleNames.Employee };

        OrganizationAssignmentRules
            .AllowsAssignment(roles, OrganizationType.Municipality, MunicipalityRoleNames.Employee)
            .ShouldBeTrue();

        /* Holding the municipality role is not enough to sit in a supervisor slot. */
        OrganizationAssignmentRules
            .AllowsAssignment(roles, OrganizationType.Municipality, MunicipalityRoleNames.Supervisor)
            .ShouldBeFalse();
    }

    [Fact]
    public void No_Role_And_Unknown_Role_Never_Match()
    {
        OrganizationAssignmentRules.AllowsAssignment(Enumerable.Empty<string>(), OrganizationType.Ministry)
            .ShouldBeFalse();

        OrganizationAssignmentRules.AllowsAssignment(new[] { "RegionalCoordinator" }, OrganizationType.Ministry)
            .ShouldBeFalse();
    }
}
