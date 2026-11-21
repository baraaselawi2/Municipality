using Municipality.Admin;
using Xunit;

namespace Municipality.EntityFrameworkCore.Admin;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreTeamsAppServiceTests : TeamsAppServiceTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
