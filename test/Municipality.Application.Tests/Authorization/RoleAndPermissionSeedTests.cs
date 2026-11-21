using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Admin.Permissions;
using Municipality.Citizen.Permissions;
using Municipality.Identity;
using Shouldly;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Xunit;

namespace Municipality.Authorization;

/// <summary>
/// Locks in the Phase-1 authorization baseline: the seven application roles are seeded and each
/// role's grants match the documented matrix exactly. The matrix is restated here on purpose - a
/// test that read it back from the seeder could not catch a seeder mistake.
/// </summary>
public abstract class RoleAndPermissionSeedTests<TStartupModule> : MunicipalityApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private static readonly string[] ExpectedRoleNames =
    [
        MunicipalityRoleNames.SuperAdmin,
        MunicipalityRoleNames.Ministry,
        MunicipalityRoleNames.Governorate,
        MunicipalityRoleNames.Municipality,
        MunicipalityRoleNames.Supervisor,
        MunicipalityRoleNames.Employee,
        MunicipalityRoleNames.Citizen
    ];

    private static readonly string[] CitizenPermissions =
    [
        MunicipalityCitizenPermissions.Issues.Create,
        MunicipalityCitizenPermissions.Issues.View,
        MunicipalityCitizenPermissions.Categories.View,
        MunicipalityCitizenPermissions.Notifications.View,
        MunicipalityCitizenPermissions.Notifications.MarkAsRead
    ];

    /// <summary>
    /// Administrative permissions held by SuperAdmin alone: organization-tree maintenance and
    /// category maintenance are not delegated to any operational role in Phase 1.
    /// </summary>
    private static readonly string[] SuperAdminOnlyAdminPermissions =
    [
        MunicipalityAdminPermissions.Organizations.Create,
        MunicipalityAdminPermissions.Organizations.Update,
        MunicipalityAdminPermissions.Categories.Manage
    ];

    private static readonly Dictionary<string, string[]> ExpectedAdminGrants = new()
    {
        [MunicipalityRoleNames.Ministry] =
        [
            MunicipalityAdminPermissions.Issues.View,
            MunicipalityAdminPermissions.Organizations.View,
            MunicipalityAdminPermissions.SupportRequests.View,
            MunicipalityAdminPermissions.SupportRequests.Accept,
            MunicipalityAdminPermissions.SupportRequests.Reject,
            MunicipalityAdminPermissions.SupportRequests.Fulfill,
            MunicipalityAdminPermissions.Reports.View,
            MunicipalityAdminPermissions.Notifications.View
        ],
        [MunicipalityRoleNames.Governorate] =
        [
            MunicipalityAdminPermissions.Issues.View,
            MunicipalityAdminPermissions.Organizations.View,
            MunicipalityAdminPermissions.Teams.View,
            MunicipalityAdminPermissions.Categories.View,
            MunicipalityAdminPermissions.SupportRequests.View,
            MunicipalityAdminPermissions.SupportRequests.Create,
            MunicipalityAdminPermissions.SupportRequests.Accept,
            MunicipalityAdminPermissions.SupportRequests.Reject,
            MunicipalityAdminPermissions.SupportRequests.Fulfill,
            MunicipalityAdminPermissions.Reports.View,
            MunicipalityAdminPermissions.Notifications.View
        ],
        [MunicipalityRoleNames.Municipality] =
        [
            MunicipalityAdminPermissions.Issues.View,
            MunicipalityAdminPermissions.Issues.SetPriority,
            MunicipalityAdminPermissions.Issues.AssignTeam,
            MunicipalityAdminPermissions.Issues.Verify,
            MunicipalityAdminPermissions.Issues.RejectResolution,
            MunicipalityAdminPermissions.Issues.RequestSupport,
            MunicipalityAdminPermissions.Teams.View,
            MunicipalityAdminPermissions.Teams.Create,
            MunicipalityAdminPermissions.Teams.Update,
            MunicipalityAdminPermissions.Teams.ManageMembers,
            MunicipalityAdminPermissions.Teams.AssignSupervisor,
            MunicipalityAdminPermissions.Organizations.View,
            MunicipalityAdminPermissions.Categories.View,
            MunicipalityAdminPermissions.SupportRequests.View,
            MunicipalityAdminPermissions.SupportRequests.Create,
            MunicipalityAdminPermissions.Reports.View,
            MunicipalityAdminPermissions.Notifications.View,
            MunicipalityAdminPermissions.Notifications.Manage
        ],
        [MunicipalityRoleNames.Supervisor] =
        [
            MunicipalityAdminPermissions.Issues.View,
            MunicipalityAdminPermissions.Issues.SubmitResolution,
            MunicipalityAdminPermissions.Teams.View,
            MunicipalityAdminPermissions.Categories.View,
            MunicipalityAdminPermissions.Notifications.View
        ],
        [MunicipalityRoleNames.Employee] =
        [
            MunicipalityAdminPermissions.Issues.View,
            MunicipalityAdminPermissions.Issues.MarkWorkReady,
            MunicipalityAdminPermissions.Teams.View,
            MunicipalityAdminPermissions.Notifications.View
        ]
    };

    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IPermissionManager _permissionManager;

    protected RoleAndPermissionSeedTests()
    {
        _roleRepository = GetRequiredService<IIdentityRoleRepository>();
        _permissionManager = GetRequiredService<IPermissionManager>();
    }

    [Fact]
    public async Task All_Application_Roles_Should_Be_Seeded()
    {
        var roles = await _roleRepository.GetListAsync(ExpectedRoleNames);

        roles.Count.ShouldBe(ExpectedRoleNames.Length);
        foreach (var roleName in ExpectedRoleNames)
        {
            roles.ShouldContain(r => r.Name == roleName);
        }
    }

    [Fact]
    public async Task SuperAdmin_Should_Hold_Every_Application_Permission()
    {
        var expected = ExpectedAdminGrants.Values
            .SelectMany(grants => grants)
            .Concat(SuperAdminOnlyAdminPermissions)
            .Concat(CitizenPermissions)
            .Distinct()
            .OrderBy(p => p)
            .ToList();

        var granted = await GetGrantedAsync(MunicipalityRoleNames.SuperAdmin);

        granted.OrderBy(p => p).ToList().ShouldBe(expected);
    }

    [Theory]
    [InlineData(MunicipalityRoleNames.Ministry)]
    [InlineData(MunicipalityRoleNames.Governorate)]
    [InlineData(MunicipalityRoleNames.Municipality)]
    [InlineData(MunicipalityRoleNames.Supervisor)]
    [InlineData(MunicipalityRoleNames.Employee)]
    public async Task Staff_Role_Grants_Should_Match_The_Matrix(string roleName)
    {
        var granted = await GetGrantedAsync(roleName);

        granted.ShouldNotContain(p => p.StartsWith(MunicipalityCitizenPermissions.GroupName + "."));
        granted.OrderBy(p => p).ToList().ShouldBe(ExpectedAdminGrants[roleName].OrderBy(p => p).ToList());
    }

    [Fact]
    public async Task Citizen_Role_Should_Hold_Only_Citizen_Permissions()
    {
        var granted = await GetGrantedAsync(MunicipalityRoleNames.Citizen);

        granted.OrderBy(p => p).ToList().ShouldBe(CitizenPermissions.OrderBy(p => p).ToList());
    }

    [Fact]
    public async Task Only_Municipality_Should_Verify_And_Reject_Resolutions()
    {
        var municipality = await GetGrantedAsync(MunicipalityRoleNames.Municipality);
        municipality.ShouldContain(MunicipalityAdminPermissions.Issues.Verify);
        municipality.ShouldContain(MunicipalityAdminPermissions.Issues.RejectResolution);

        foreach (var roleName in new[] { MunicipalityRoleNames.Supervisor, MunicipalityRoleNames.Employee })
        {
            var granted = await GetGrantedAsync(roleName);
            granted.ShouldNotContain(MunicipalityAdminPermissions.Issues.Verify);
            granted.ShouldNotContain(MunicipalityAdminPermissions.Issues.RejectResolution);
        }
    }

    [Fact]
    public async Task Only_Supervisor_Should_Submit_Resolutions()
    {
        (await GetGrantedAsync(MunicipalityRoleNames.Supervisor))
            .ShouldContain(MunicipalityAdminPermissions.Issues.SubmitResolution);

        foreach (var roleName in new[] { MunicipalityRoleNames.Municipality, MunicipalityRoleNames.Employee })
        {
            (await GetGrantedAsync(roleName))
                .ShouldNotContain(MunicipalityAdminPermissions.Issues.SubmitResolution);
        }
    }

    [Fact]
    public async Task Only_Municipality_Should_Set_Priority_And_Assign_Teams()
    {
        (await GetGrantedAsync(MunicipalityRoleNames.Municipality))
            .ShouldContain(MunicipalityAdminPermissions.Issues.AssignTeam);

        foreach (var roleName in new[] { MunicipalityRoleNames.Ministry, MunicipalityRoleNames.Governorate,
                                         MunicipalityRoleNames.Supervisor, MunicipalityRoleNames.Employee })
        {
            var granted = await GetGrantedAsync(roleName);
            granted.ShouldNotContain(MunicipalityAdminPermissions.Issues.SetPriority);
            granted.ShouldNotContain(MunicipalityAdminPermissions.Issues.AssignTeam);
        }
    }

    [Fact]
    public async Task Only_Ministry_And_Governorate_Should_Decide_Support_Requests()
    {
        (await GetGrantedAsync(MunicipalityRoleNames.Ministry))
            .ShouldContain(MunicipalityAdminPermissions.SupportRequests.Accept);
        (await GetGrantedAsync(MunicipalityRoleNames.Governorate))
            .ShouldContain(MunicipalityAdminPermissions.SupportRequests.Accept);

        var municipality = await GetGrantedAsync(MunicipalityRoleNames.Municipality);
        municipality.ShouldContain(MunicipalityAdminPermissions.SupportRequests.Create);
        municipality.ShouldNotContain(MunicipalityAdminPermissions.SupportRequests.Accept);
        municipality.ShouldNotContain(MunicipalityAdminPermissions.SupportRequests.Fulfill);
    }

    [Fact]
    public async Task No_Staff_Role_Should_Maintain_The_Organization_Tree_Or_Categories()
    {
        foreach (var roleName in ExpectedAdminGrants.Keys)
        {
            var granted = await GetGrantedAsync(roleName);
            foreach (var permission in SuperAdminOnlyAdminPermissions)
            {
                granted.ShouldNotContain(permission);
            }
        }
    }

    private async Task<List<string>> GetGrantedAsync(string roleName)
    {
        var grants = await _permissionManager.GetAllAsync(RolePermissionValueProvider.ProviderName, roleName);

        return grants
            .Where(g => g.IsGranted &&
                        (g.Name.StartsWith(MunicipalityAdminPermissions.GroupName + ".") ||
                         g.Name.StartsWith(MunicipalityCitizenPermissions.GroupName + ".")))
            .Select(g => g.Name)
            .ToList();
    }
}
