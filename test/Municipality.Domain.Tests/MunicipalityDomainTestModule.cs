using Volo.Abp.Modularity;

namespace Municipality;

[DependsOn(
    typeof(MunicipalityDomainModule),
    typeof(MunicipalityTestBaseModule)
)]
public class MunicipalityDomainTestModule : AbpModule
{

}
