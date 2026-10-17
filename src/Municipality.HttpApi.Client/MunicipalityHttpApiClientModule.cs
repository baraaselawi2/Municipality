using Microsoft.Extensions.DependencyInjection;
using Municipality.Admin;
using Municipality.Citizen;
using Volo.Abp.Account;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.VirtualFileSystem;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;

namespace Municipality;

[DependsOn(
    typeof(MunicipalityCitizenApplicationContractsModule),
    typeof(MunicipalityAdminApplicationContractsModule),
    typeof(AbpPermissionManagementHttpApiClientModule),
    typeof(AbpFeatureManagementHttpApiClientModule),
    typeof(AbpAccountHttpApiClientModule),
    typeof(AbpIdentityHttpApiClientModule),
    typeof(AbpSettingManagementHttpApiClientModule)
)]
public class MunicipalityHttpApiClientModule : AbpModule
{
    public const string RemoteServiceName = "Default";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(MunicipalityCitizenApplicationContractsModule).Assembly,
            RemoteServiceName
        );

        context.Services.AddHttpClientProxies(
            typeof(MunicipalityAdminApplicationContractsModule).Assembly,
            RemoteServiceName
        );

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<MunicipalityHttpApiClientModule>();
        });
    }
}
