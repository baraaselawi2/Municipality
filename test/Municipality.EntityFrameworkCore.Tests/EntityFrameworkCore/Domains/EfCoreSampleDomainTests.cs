using Municipality.Samples;
using Xunit;

namespace Municipality.EntityFrameworkCore.Domains;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
