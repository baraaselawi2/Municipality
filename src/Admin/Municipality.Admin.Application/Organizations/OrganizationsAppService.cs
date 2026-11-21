using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Organizations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace Municipality.Admin.Organizations;

/* Only the leaf permissions appear in the grant matrix, so each method names its own leaf instead
 * of relying on a class-level group permission nobody is granted. */
public class OrganizationsAppService : MunicipalityAdminAppService, IOrganizationsAppService
{
    private readonly OrganizationManager _organizationManager;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationQueryStore _organizationQueryStore;
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;
    private readonly ICurrentUserScope _currentUserScope;
    private readonly IMunicipalityBoundaryService _boundaryService;
    private readonly IRepository<IdentityUser, Guid> _userRepository;

    public OrganizationsAppService(
        OrganizationManager organizationManager,
        IOrganizationRepository organizationRepository,
        IOrganizationQueryStore organizationQueryStore,
        IUserOrganizationAssignmentRepository userOrganizationAssignmentRepository,
        ICurrentUserScope currentUserScope,
        IMunicipalityBoundaryService boundaryService,
        IRepository<IdentityUser, Guid> userRepository)
    {
        _organizationManager = organizationManager;
        _organizationRepository = organizationRepository;
        _organizationQueryStore = organizationQueryStore;
        _userOrganizationAssignmentRepository = userOrganizationAssignmentRepository;
        _currentUserScope = currentUserScope;
        _boundaryService = boundaryService;
        _userRepository = userRepository;
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.View)]
    public async Task<OrganizationDto> GetAsync(Guid id)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(id);

        return Map(await GetRowAsync(id));
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.View)]
    public async Task<PagedResultDto<OrganizationDto>> GetListAsync(GetOrganizationsInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        var filter = new OrganizationListFilter(
            scope.IsGlobal ? null : scope.OrganizationIds,
            input.Type,
            input.ParentOrganizationId,
            input.Name,
            input.IsActive);

        var totalCount = await _organizationQueryStore.GetCountAsync(filter);

        var organizations = await _organizationQueryStore.GetListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<OrganizationDto>(
            totalCount,
            organizations.Select(Map).ToList());
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Create)]
    public async Task<OrganizationDto> CreateAsync(CreateOrganizationDto input)
    {
        /* A new node is only reachable through a parent the caller already sees. A parentless
         * Ministry has no parent to gate on, so it is limited to an unscoped caller. */
        await EnsureParentInScopeAsync(input.ParentOrganizationId);

        var organization = await _organizationManager.CreateAsync(
            input.Name,
            input.Type,
            input.ParentOrganizationId);

        return Map(await GetRowAsync(organization.Id));
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Update)]
    public async Task<OrganizationDto> UpdateAsync(Guid id, UpdateOrganizationDto input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(id);

        var current = await GetRowAsync(id);

        /* Only a named new parent has to be visible: an omitted parent keeps the current placement,
         * which the caller already reached. */
        if (input.ParentOrganizationId.HasValue &&
            input.ParentOrganizationId != current.ParentOrganizationId)
        {
            await _currentUserScope.EnsureOrganizationInScopeAsync(input.ParentOrganizationId.Value);
        }

        var updated = await _organizationManager.UpdateAsync(
            id,
            input.Name,
            input.Type,
            input.ParentOrganizationId);

        return Map(await GetRowAsync(updated.Id));
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Update)]
    public async Task<OrganizationDto> SetIsActiveAsync(Guid id, SetOrganizationIsActiveDto input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(id);

        var organization = await _organizationManager.SetIsActiveAsync(id, input.IsActive);

        return Map(await GetRowAsync(organization.Id));
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Update)]
    public async Task<UserOrganizationAssignmentDto> AssignUserToOrganizationAsync(
        AssignUserToOrganizationDto input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(input.OrganizationId);
        await _currentUserScope.EnsureUserAssignableAsync(input.UserId);

        var assignment = await _organizationManager.AssignUserAsync(input.UserId, input.OrganizationId);

        return new UserOrganizationAssignmentDto
        {
            UserId = assignment.UserId,
            OrganizationId = assignment.OrganizationId,
            AssignedAt = assignment.AssignedAt
        };
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Update)]
    public async Task RemoveUserFromOrganizationAsync(RemoveUserFromOrganizationDto input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(input.OrganizationId);
        await _currentUserScope.EnsureUserInScopeAsync(input.UserId);

        /* The row is ended, not deleted. Without a current binding the user's next scope resolution
         * finds no branch, so a branch-scoped user sees nothing until someone binds them again. */
        await _organizationManager.RemoveUserAsync(input.UserId, input.OrganizationId);
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.View)]
    public async Task<PagedResultDto<AssignedUserDto>> GetAssignedUsersAsync(GetAssignedUsersInput input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(input.OrganizationId);

        var totalCount = await _userOrganizationAssignmentRepository
            .GetCountByOrganizationIdAsync(input.OrganizationId);

        var assignments = await _userOrganizationAssignmentRepository.GetPagedListByOrganizationIdAsync(
            input.OrganizationId,
            input.SkipCount,
            input.MaxResultCount);

        if (assignments.Count == 0)
        {
            return new PagedResultDto<AssignedUserDto>(totalCount, new List<AssignedUserDto>());
        }

        var userIds = assignments.Select(x => x.UserId).ToList();

        var users = await _userRepository
            .GetListAsync(x => userIds.Contains(x.Id), includeDetails: false);

        var userById = users.ToDictionary(x => x.Id);

        var items = assignments
            .Where(assignment => userById.ContainsKey(assignment.UserId))
            .Select(assignment =>
            {
                var user = userById[assignment.UserId];

                return new AssignedUserDto
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Name = user.Name,
                    Surname = user.Surname,
                    Email = user.Email,
                    AssignedAt = assignment.AssignedAt
                };
            })
            .ToList();

        return new PagedResultDto<AssignedUserDto>(totalCount, items);
    }

    private async Task EnsureParentInScopeAsync(Guid? parentOrganizationId)
    {
        if (parentOrganizationId.HasValue)
        {
            await _currentUserScope.EnsureOrganizationInScopeAsync(parentOrganizationId.Value);
            return;
        }

        var scope = await _currentUserScope.ResolveAsync();

        if (!scope.IsGlobal)
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    private async Task<Organization> GetOrganizationAsync(Guid id)
    {
        return await _organizationRepository.FindAsync(id)
               ?? throw MunicipalityExceptions.NotFound();
    }

    /* A write answers with the row every other caller reads: the aggregate is what the domain rules
     * changed, but the response is shaped by the one read model, so a mutation cannot be reported
     * differently from the page it just changed. */
    private async Task<OrganizationListRow> GetRowAsync(Guid id)
    {
        return await _organizationQueryStore.GetListRowAsync(id)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private static OrganizationDto Map(OrganizationListRow row)
    {
        return new OrganizationDto
        {
            Id = row.Id,
            Name = row.Name,
            Type = row.Type,
            ParentOrganizationId = row.ParentOrganizationId,
            IsActive = row.IsActive,
            HasBoundary = row.HasBoundary
        };
    }

    [Authorize(MunicipalityAdminPermissions.Organizations.Update)]
    public async Task<OrganizationDto> SetBoundaryAsync(
        Guid id,
        SetOrganizationBoundaryDto input)
    {
        await _currentUserScope.EnsureOrganizationInScopeAsync(id);

        var organization = await GetOrganizationAsync(id);

        if (input.Wkt == null)
        {
            if (organization.Type == OrganizationType.Municipality)
            {
                /* Without a polygon no citizen point can ever resolve to this municipality, so
                 * clearing is a bigger action than editing and is refused. */
                throw new UserFriendlyException(
                    "A municipality boundary cannot be removed once set.",
                    MunicipalityDomainErrorCodes.BoundaryNotOnMunicipality);
            }

            organization.ClearBoundary();
        }
        else
        {
            organization.EnsureCanHoldBoundary();

            var envelope = await _boundaryService.ValidateAsync(input.Wkt, organization.Id);
            organization.SetBoundary(input.Wkt, envelope);
        }

        await _organizationRepository.UpdateAsync(organization, autoSave: true);

        return Map(await GetRowAsync(organization.Id));
    }
}
