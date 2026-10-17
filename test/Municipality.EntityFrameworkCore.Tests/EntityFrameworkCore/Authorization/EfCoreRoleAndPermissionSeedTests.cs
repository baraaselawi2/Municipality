using Municipality.Authorization;
using Xunit;

namespace Municipality.EntityFrameworkCore.Authorization;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreRoleAndPermissionSeedTests : RoleAndPermissionSeedTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
