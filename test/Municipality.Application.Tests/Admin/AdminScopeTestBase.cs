using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Municipality.Admin.Authorization;
using Municipality.Admin.Organizations;
using Municipality.Admin.Teams;
using Municipality.Identity;
using Municipality.Organizations;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;

namespace Municipality.Admin;

/// <summary>
/// Shared fixtures for the Phase-2 server-side scope tests. Authorization is switched off by
/// <c>AddAlwaysAllowAuthorization</c> in the test module, so these tests only measure what the scope
/// layer itself enforces - which is the point: the permission grants were locked in by the Phase-1
/// seed tests, and the scope has to hold the line even when permissions say yes.
/// </summary>
public abstract class AdminScopeTestBase<TStartupModule> : MunicipalityApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    /* xUnit builds a new fixture instance per test and the whole collection shares one in-memory
     * database, so every name carries a per-instance token plus a per-test counter. */
    private readonly string _nameToken = Guid.NewGuid().ToString("N");

    private int _sequence;

    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private readonly IdentityUserManager _identityUserManager;

    protected AdminScopeTestBase()
    {
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        _identityUserManager = GetRequiredService<IdentityUserManager>();
    }

    /* These resolve on every access on purpose. CurrentUserScope memoizes the scope per instance, so
     * holding one in a field would leak the previous caller's scope into the next impersonation. */
    protected IOrganizationsAppService Organizations => GetRequiredService<IOrganizationsAppService>();

    protected ITeamsAppService Teams => GetRequiredService<ITeamsAppService>();

    protected ICurrentUserScope Scope => GetRequiredService<ICurrentUserScope>();

    protected string UniqueName(string prefix)
    {
        return $"{prefix}-{++_sequence}-{_nameToken}";
    }

    protected IDisposable ActAs(TestUser user)
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, user.Id.ToString()),
            new(AbpClaimTypes.UserName, user.UserName)
        };

        claims.AddRange(user.RoleNames.Select(roleName => new Claim(AbpClaimTypes.Role, roleName)));

        return _currentPrincipalAccessor.Change(claims);
    }

    /// <summary>
    /// The template ships a FakeCurrentPrincipalAccessor that signs every test in as the built-in
    /// admin, so an unauthenticated caller has to be asked for explicitly.
    /// </summary>
    protected IDisposable ActAsUnauthenticated()
    {
        return _currentPrincipalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity()));
    }

    protected async Task<TestUser> CreateUserAsync(params string[] roleNames)
    {
        var userName = UniqueName("staff");

        /* Created through IdentityUserManager rather than IIdentityUserAppService: the app service
         * filters the requested roles by whoever is currently signed in, which would make the fixture
         * depend on the very authorization behaviour these tests are about. No password is needed -
         * none of these accounts signs in. */
        var identityUser = new IdentityUser(
            Guid.NewGuid(),
            userName,
            $"{userName}@example.invalid");

        /* IdentityUserManager is not an application service, so it gets no unit of work of its own. */
        await WithUnitOfWorkAsync(async () =>
        {
            (await _identityUserManager.CreateAsync(identityUser)).CheckErrors();
            (await _identityUserManager.SetRolesAsync(identityUser, roleNames)).CheckErrors();
        });

        return new TestUser(identityUser.Id, userName, roleNames);
    }

    protected Task<TestUser> CreateSuperAdminAsync()
    {
        return CreateUserAsync(MunicipalityRoleNames.SuperAdmin);
    }

    /// <summary>
    /// Ministry over two Governorates, the first holding two Municipalities and the second one.
    /// Created through the application service while impersonating a SuperAdmin, so the tree is built
    /// by the same code path the tests then measure.
    /// </summary>
    protected async Task<OrganizationTree> CreateTreeAsync()
    {
        var superAdmin = await CreateSuperAdminAsync();

        using (ActAs(superAdmin))
        {
            var ministry = await Organizations.CreateAsync(new CreateOrganizationDto
            {
                Name = UniqueName("Ministry"),
                Type = OrganizationType.Ministry
            });

            var firstGovernorate = await CreateChildAsync(ministry, OrganizationType.Governorate, "Governorate");
            var secondGovernorate = await CreateChildAsync(ministry, OrganizationType.Governorate, "Governorate");

            var firstMunicipality = await CreateChildAsync(firstGovernorate, OrganizationType.Municipality, "City");
            var secondMunicipality = await CreateChildAsync(firstGovernorate, OrganizationType.Municipality, "City");
            var thirdMunicipality = await CreateChildAsync(secondGovernorate, OrganizationType.Municipality, "City");

            return new OrganizationTree(
                superAdmin,
                ministry,
                firstGovernorate,
                secondGovernorate,
                firstMunicipality,
                secondMunicipality,
                thirdMunicipality);
        }
    }

    protected async Task<OrganizationDto> CreateChildAsync(
        OrganizationDto parent,
        OrganizationType type,
        string prefix)
    {
        return await Organizations.CreateAsync(new CreateOrganizationDto
        {
            Name = UniqueName(prefix),
            Type = type,
            ParentOrganizationId = parent.Id
        });
    }

    protected async Task BindAsync(OrganizationTree tree, TestUser user, OrganizationDto organization)
    {
        using (ActAs(tree.SuperAdmin))
        {
            await Organizations.AssignUserToOrganizationAsync(new AssignUserToOrganizationDto
            {
                UserId = user.Id,
                OrganizationId = organization.Id
            });
        }
    }

    protected async Task<TeamDto> CreateTeamAsync(
        OrganizationTree tree,
        OrganizationDto municipality,
        string prefix = "Team")
    {
        using (ActAs(tree.SuperAdmin))
        {
            return await Teams.CreateAsync(new CreateTeamDto
            {
                MunicipalityId = municipality.Id,
                Name = UniqueName(prefix)
            });
        }
    }

    protected async Task<TeamMemberDto> AddEmployeeAsync(
        OrganizationTree tree,
        TeamDto team,
        TestUser employee)
    {
        using (ActAs(tree.SuperAdmin))
        {
            return await Teams.AddEmployeeToTeamAsync(new AddEmployeeToTeamDto
            {
                TeamId = team.Id,
                EmployeeId = employee.Id
            });
        }
    }

    protected async Task<TeamMemberDto> AssignSupervisorAsync(
        OrganizationTree tree,
        TeamDto team,
        TestUser supervisor)
    {
        using (ActAs(tree.SuperAdmin))
        {
            return await Teams.AssignSupervisorToTeamAsync(new AssignSupervisorToTeamDto
            {
                TeamId = team.Id,
                SupervisorId = supervisor.Id
            });
        }
    }

    /// <summary>
    /// Asserts a set of identifiers without depending on the order the database returned them in.
    /// </summary>
    protected static void ShouldBeTheSameSet(IEnumerable<Guid> actual, params Guid[] expected)
    {
        actual.OrderBy(x => x).ToList().ShouldBe(expected.OrderBy(x => x).ToList());
    }

    /// <summary>
    /// Asserts the fail-closed answer: an id the caller may not see and an id that does not exist at
    /// all have to leave the same error code, so a probe cannot tell them apart.
    /// </summary>
    protected static void ShouldBeNotFound(UserFriendlyException exception)
    {
        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.RecordNotFound);
    }

    protected sealed record TestUser(Guid Id, string UserName, string[] RoleNames);

    protected sealed record OrganizationTree(
        TestUser SuperAdmin,
        OrganizationDto Ministry,
        OrganizationDto FirstGovernorate,
        OrganizationDto SecondGovernorate,
        OrganizationDto FirstMunicipality,
        OrganizationDto SecondMunicipality,
        OrganizationDto ThirdMunicipality)
    {
        public OrganizationDto[] AllOrganizations =>
            [Ministry, FirstGovernorate, SecondGovernorate, FirstMunicipality, SecondMunicipality, ThirdMunicipality];
    }
}
