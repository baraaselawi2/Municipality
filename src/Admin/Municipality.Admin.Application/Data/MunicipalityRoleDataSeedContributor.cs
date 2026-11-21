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
    private readonly IdentityUserManager _userManager;
    private readonly IAbpHostEnvironment _hostEnvironment;

    public MunicipalityRoleDataSeedContributor(
        RoleManager<IdentityRole> roleManager,
        IdentityUserManager userManager,
        IAbpHostEnvironment hostEnvironment)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _hostEnvironment = hostEnvironment;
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

        await AddBuiltInAdminToSuperAdminInDevelopmentAsync();
    }

    /// <summary>
    /// The template's admin account holds none of the seven roles and has no organization
    /// assignment, so the fail-closed scope rule would leave it seeing nothing. Binding it to
    /// SuperAdmin keeps local smoke tests working. Development only: a production administrator is
    /// granted SuperAdmin deliberately, never by a seeder.
    /// </summary>
    private async Task AddBuiltInAdminToSuperAdminInDevelopmentAsync()
    {
        if (!_hostEnvironment.IsDevelopment())
        {
            return;
        }

        var adminUser = await _userManager
            .FindByNameAsync(IdentityDataSeedContributor.AdminUserNameDefaultValue);

        if (adminUser == null)
        {
            return;
        }

        if ((await _userManager.GetRolesAsync(adminUser)).Contains(MunicipalityRoleNames.SuperAdmin))
        {
            return;
        }

        var result = await _userManager.AddToRoleAsync(adminUser, MunicipalityRoleNames.SuperAdmin);
        if (!result.Succeeded)
        {
            throw new BusinessException(
                $"Failed to add the built-in admin account to '{MunicipalityRoleNames.SuperAdmin}'. " +
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
