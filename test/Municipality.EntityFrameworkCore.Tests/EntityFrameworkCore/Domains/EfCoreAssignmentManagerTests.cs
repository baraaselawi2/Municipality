using Municipality.Domain.Teams;
using Xunit;

namespace Municipality.EntityFrameworkCore.Domains;

[Collection(MunicipalityTestConsts.CollectionDefinitionName)]
public class EfCoreAssignmentManagerTests : AssignmentManagerTests<MunicipalityEntityFrameworkCoreTestModule>
{
}
