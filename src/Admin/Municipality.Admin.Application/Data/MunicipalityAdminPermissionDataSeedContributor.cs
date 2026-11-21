using System.Collections.Generic;
using System.Threading.Tasks;
using Municipality.Admin.Permissions;
using Municipality.Identity;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.PermissionManagement;

namespace Municipality.Admin.Data;

/// <summary>
/// Explicit role/permission initialization for the administration-facing use cases.
/// Permissions are granted per role from this table; no role receives everything by default.
/// </summary>
public class MunicipalityAdminPermissionDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] AllPermissions =
    [
        MunicipalityAdminPermissions.Issues.View,
        MunicipalityAdminPermissions.Issues.SetPriority,
        MunicipalityAdminPermissions.Issues.AssignTeam,
        MunicipalityAdminPermissions.Issues.SubmitResolution,
        MunicipalityAdminPermissions.Issues.MarkWorkReady,
        MunicipalityAdminPermissions.Issues.Verify,
        MunicipalityAdminPermissions.Issues.RejectResolution,
        MunicipalityAdminPermissions.Issues.RequestSupport,
        MunicipalityAdminPermissions.Teams.View,
        MunicipalityAdminPermissions.Teams.Create,
        MunicipalityAdminPermissions.Teams.Update,
        MunicipalityAdminPermissions.Teams.ManageMembers,
        MunicipalityAdminPermissions.Teams.AssignSupervisor,
        MunicipalityAdminPermissions.Organizations.View,
        MunicipalityAdminPermissions.Organizations.Create,
        MunicipalityAdminPermissions.Organizations.Update,
        MunicipalityAdminPermissions.Categories.View,
        MunicipalityAdminPermissions.Categories.Manage,
        MunicipalityAdminPermissions.SupportRequests.View,
        MunicipalityAdminPermissions.SupportRequests.Create,
        MunicipalityAdminPermissions.SupportRequests.Accept,
        MunicipalityAdminPermissions.SupportRequests.Reject,
        MunicipalityAdminPermissions.SupportRequests.Fulfill,
        MunicipalityAdminPermissions.Reports.View,
        MunicipalityAdminPermissions.Notifications.View,
        MunicipalityAdminPermissions.Notifications.Manage
    ];

    private static readonly Dictionary<string, string[]> RoleGrants = new()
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
            /* The ministry answers support requests raised against it, so it needs the inbox that
             * tells them a request arrived. */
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
            /* Reporting that the field work is done is the employee's only write on an issue; the
             * official resolution still belongs to the supervisor. */
            MunicipalityAdminPermissions.Issues.MarkWorkReady,
            MunicipalityAdminPermissions.Teams.View,
            MunicipalityAdminPermissions.Notifications.View
        ]
    };

    private readonly IPermissionManager _permissionManager;

    public MunicipalityAdminPermissionDataSeedContributor(IPermissionManager permissionManager)
    {
        _permissionManager = permissionManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        foreach (var permission in AllPermissions)
        {
            await _permissionManager.SetAsync(permission, RolePermissionValueProvider.ProviderName,
                MunicipalityRoleNames.SuperAdmin, true);
        }

        foreach (var (roleName, permissions) in RoleGrants)
        {
            foreach (var permission in permissions)
            {
                await _permissionManager.SetAsync(permission, RolePermissionValueProvider.ProviderName, roleName, true);
            }
        }
    }
}
