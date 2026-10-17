using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Municipality.Identity;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Municipality.Admin.Data;

/// <summary>
/// Creates the seven application roles. ABP's built-in identity seeding only creates the
/// "admin" role, so the application roles are bootstrapped explicitly here.
/// </summary>
public class MunicipalityRoleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] RoleNames =
    [
        MunicipalityRoleNames.SuperAdmin,
        MunicipalityRoleNames.Ministry,
        MunicipalityRoleNames.Governorate,
        MunicipalityRoleNames.Municipality,
        MunicipalityRoleNames.Supervisor,
        MunicipalityRoleNames.Employee,
        MunicipalityRoleNames.Citizen
    ];

    private readonly RoleManager<IdentityRole> _roleManager;

    public MunicipalityRoleDataSeedContributor(RoleManager<IdentityRole> roleManager)
    {
        _roleManager = roleManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        foreach (var roleName in RoleNames)
        {
            if (await _roleManager.FindByNameAsync(roleName) != null)
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(
                new IdentityRole(Guid.NewGuid(), roleName) { IsStatic = true });
            if (!result.Succeeded)
            {
                throw new BusinessException(
                    $"Failed to create the role '{roleName}'. " +
                    string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
