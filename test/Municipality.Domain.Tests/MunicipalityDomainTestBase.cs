using Volo.Abp.Modularity;

namespace Municipality;

/* Inherit from this class for your domain layer tests. */
public abstract class MunicipalityDomainTestBase<TStartupModule> : MunicipalityTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
