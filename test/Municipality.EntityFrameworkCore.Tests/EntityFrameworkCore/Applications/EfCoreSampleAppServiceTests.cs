using Municipality.Samples;
using Xunit;

namespace Municipality.EntityFrameworkCore.Applications;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
