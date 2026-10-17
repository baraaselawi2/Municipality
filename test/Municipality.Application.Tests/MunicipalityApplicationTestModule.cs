using Municipality.Admin;
using Municipality.Citizen;
using Volo.Abp.Modularity;

namespace Municipality;

[DependsOn(
    typeof(MunicipalityCitizenApplicationModule),
    typeof(MunicipalityAdminApplicationModule),
    typeof(MunicipalityDomainTestModule)
)]
public class MunicipalityApplicationTestModule : AbpModule
{
}
