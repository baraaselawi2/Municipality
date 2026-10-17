using Xunit;

namespace Municipality.EntityFrameworkCore;

[CollectionDefinition(MunicipalityTestConsts.CollectionDefinitionName)]
public class MunicipalityEntityFrameworkCoreCollection : ICollectionFixture<MunicipalityEntityFrameworkCoreFixture>
{

}
