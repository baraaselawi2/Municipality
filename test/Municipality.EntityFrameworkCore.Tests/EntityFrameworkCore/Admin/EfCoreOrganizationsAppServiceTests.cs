using Municipality.Admin;
using Xunit;

namespace Municipality.EntityFrameworkCore.Admin;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreOrganizationsAppServiceTests : OrganizationsAppServiceTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
