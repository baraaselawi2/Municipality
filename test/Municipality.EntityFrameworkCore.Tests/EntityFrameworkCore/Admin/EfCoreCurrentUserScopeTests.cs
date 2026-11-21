using Municipality.Admin;
using Xunit;

namespace Municipality.EntityFrameworkCore.Admin;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreCurrentUserScopeTests : CurrentUserScopeTests<MunicipalityEntityFrameworkCoreTestModule>
{

}
