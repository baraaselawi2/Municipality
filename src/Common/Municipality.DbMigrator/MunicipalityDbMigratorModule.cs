using Municipality.Admin;
using Municipality.Citizen;
using Municipality.EntityFrameworkCore;
using Volo.Abp.Autofac;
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
}
