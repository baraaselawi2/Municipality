using Microsoft.Extensions.DependencyInjection;
using Municipality.Admin;
using Municipality.Citizen;
using Municipality.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Modularity;

namespace Municipality.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(MunicipalityEntityFrameworkCoreModule),
    typeof(MunicipalityCitizenApplicationModule),
    typeof(MunicipalityAdminApplicationModule)
)]
public class MunicipalityDbMigratorModule : AbpModule
{
    private string _environmentName = "Production";

    /* ABP's IAbpHostEnvironment keeps its Production default in this console host, so an
     * environment-gated seeder would silently do nothing here even when the migrator is run for the
     * Development database. Mapping the host environment makes the gate mean the same thing it means
     * in the web hosts. The generic host publishes DOTNET_ENVIRONMENT as the "environment" key. */
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _environmentName = context.Services.GetConfiguration()["environment"] ?? "Production";
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        context.ServiceProvider
            .GetRequiredService<IAbpHostEnvironment>()
            .EnvironmentName = _environmentName;
    }
}
