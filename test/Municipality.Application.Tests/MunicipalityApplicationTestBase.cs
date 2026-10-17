using Volo.Abp.Modularity;

namespace Municipality;

public abstract class MunicipalityApplicationTestBase<TStartupModule> : MunicipalityTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
