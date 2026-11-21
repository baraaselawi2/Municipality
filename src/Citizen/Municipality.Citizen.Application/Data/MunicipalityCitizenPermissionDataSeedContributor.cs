using System.Threading.Tasks;
using Municipality.Citizen.Permissions;
using Municipality.Identity;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.PermissionManagement;

namespace Municipality.Citizen.Data;

/// <summary>
/// Explicit role/permission initialization for the citizen-facing use cases.
/// SuperAdmin receives the whole group; the Citizen role receives only citizen operations.
/// </summary>
public class MunicipalityCitizenPermissionDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] AllPermissions =
    [
        MunicipalityCitizenPermissions.Issues.Create,
        MunicipalityCitizenPermissions.Issues.View,
        MunicipalityCitizenPermissions.Categories.View,
        MunicipalityCitizenPermissions.Notifications.View,
        MunicipalityCitizenPermissions.Notifications.MarkAsRead
    ];

    private readonly IPermissionManager _permissionManager;

    public MunicipalityCitizenPermissionDataSeedContributor(IPermissionManager permissionManager)
    {
        _permissionManager = permissionManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        foreach (var permission in AllPermissions)
        {
            await _permissionManager.SetAsync(permission, RolePermissionValueProvider.ProviderName,
                MunicipalityRoleNames.Citizen, true);

            await _permissionManager.SetAsync(permission, RolePermissionValueProvider.ProviderName,
                MunicipalityRoleNames.SuperAdmin, true);
        }
    }
}
