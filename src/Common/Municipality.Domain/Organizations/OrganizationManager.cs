using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.Timing;
using Municipality.Teams;

namespace Municipality.Organizations;

public class OrganizationManager : DomainService
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public OrganizationManager(
        IOrganizationRepository organizationRepository,
        IUserOrganizationAssignmentRepository userOrganizationAssignmentRepository,
        ITeamRepository teamRepository,
        IdentityUserManager userManager,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        _organizationRepository = organizationRepository;
        _userOrganizationAssignmentRepository = userOrganizationAssignmentRepository;
        _teamRepository = teamRepository;
        _userManager = userManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public virtual async Task<Organization> CreateAsync(
        string name,
        OrganizationType type,
        Guid? parentOrganizationId = null,
        CancellationToken cancellationToken = default)
    {
        var parent = await FindParentAsync(parentOrganizationId, cancellationToken);

        var organization = new Organization(_guidGenerator.Create(), name, type, parent);

        await _organizationRepository.InsertAsync(organization, autoSave: true, cancellationToken);

        return organization;
    }

    /// <summary>
    /// A null type keeps the current classification and a null parent keeps the current placement: an
    /// organization is never detached from its parent by omission. Ministry is the only type without a
    /// parent, so a placement change always names the new parent.
    /// </summary>
    public virtual async Task<Organization> UpdateAsync(
        Guid id,
        string name,
        OrganizationType? type,
        Guid? parentOrganizationId,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetExistingAsync(id, cancellationToken);

        organization.ChangeName(name);

        var targetParentId = parentOrganizationId ?? organization.ParentOrganizationId;

        if (type.HasValue || targetParentId != organization.ParentOrganizationId)
        {
            var newType = type ?? organization.Type;
            var parent = await FindParentAsync(targetParentId, cancellationToken);

            await EnsureNoCycleAsync(organization.Id, parent, cancellationToken);

            if (newType != organization.Type)
            {
                await EnsureChangeableTypeAsync(organization, cancellationToken);
            }

            organization.ChangeTypeAndParent(newType, parent);
        }

        await _organizationRepository.UpdateAsync(organization, autoSave: true, cancellationToken);

        return organization;
    }

    public virtual async Task<Organization> SetIsActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetExistingAsync(id, cancellationToken);

        if (isActive)
        {
            organization.Activate();
        }
        else
        {
            /* Deactivation is blocked bottom-up instead of cascading: silently switching off a whole
             * branch would leave active children and teams that could no longer have been created. */
            var activeChildren = await _organizationRepository
                .GetChildrenAsync(organization.Id, activeOnly: true, cancellationToken: cancellationToken);

            if (activeChildren.Count > 0)
            {
                throw new UserFriendlyException(
                    "Deactivate the child organizations first.",
                    MunicipalityDomainErrorCodes.OrganizationHasActiveChildren);
            }

            if (await _teamRepository.HasActiveTeamAsync(organization.Id, cancellationToken))
            {
                throw new UserFriendlyException(
                    "Deactivate the teams of this organization first.",
                    MunicipalityDomainErrorCodes.OrganizationHasActiveTeams);
            }

            organization.Deactivate();
        }

        await _organizationRepository.UpdateAsync(organization, autoSave: true, cancellationToken);

        return organization;
    }

    public virtual async Task<UserOrganizationAssignment> AssignUserAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetExistingAsync(organizationId, cancellationToken);

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        var roleNames = await _userManager.GetRolesAsync(user);

        if (!OrganizationAssignmentRules.AllowsAssignment(roleNames, organization.Type))
        {
            throw new UserFriendlyException(
                $"The user cannot be assigned to a {organization.Type} organization.",
                MunicipalityDomainErrorCodes.UserRoleOrganizationTypeMismatch);
        }

        var current = await _userOrganizationAssignmentRepository
            .FindCurrentByUserIdAsync(userId, cancellationToken);

        if (current != null && current.OrganizationId == organization.Id)
        {
            return current;
        }

        var now = _clock.Now;

        if (current != null)
        {
            current.End(now);
            await _userOrganizationAssignmentRepository.UpdateAsync(current, cancellationToken: cancellationToken);
        }

        var assignment = new UserOrganizationAssignment(_guidGenerator.Create(), userId, organization.Id, now);

        await _userOrganizationAssignmentRepository.InsertAsync(assignment, autoSave: true, cancellationToken);

        return assignment;
    }

    public virtual async Task RemoveUserAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var current = await _userOrganizationAssignmentRepository
            .FindCurrentByUserIdAsync(userId, cancellationToken);

        if (current == null || current.OrganizationId != organizationId)
        {
            throw new UserFriendlyException(
                "The user is not currently assigned to this organization.",
                MunicipalityDomainErrorCodes.UserNotAssignedToOrganization);
        }

        current.End(_clock.Now);

        await _userOrganizationAssignmentRepository.UpdateAsync(current, autoSave: true, cancellationToken);
    }

    private async Task<Organization> GetExistingAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _organizationRepository.FindAsync(id, cancellationToken: cancellationToken)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private async Task<Organization?> FindParentAsync(
        Guid? parentOrganizationId,
        CancellationToken cancellationToken)
    {
        if (!parentOrganizationId.HasValue)
        {
            return null;
        }

        return await GetExistingAsync(parentOrganizationId.Value, cancellationToken);
    }

    private async Task EnsureNoCycleAsync(
        Guid organizationId,
        Organization? parent,
        CancellationToken cancellationToken)
    {
        var current = parent;
        var depth = 0;

        while (current != null)
        {
            if (current.Id == organizationId)
            {
                throw new UserFriendlyException(
                    "An organization cannot be placed under one of its own descendants.",
                    MunicipalityDomainErrorCodes.OrganizationParentCycle);
            }

            if (!current.ParentOrganizationId.HasValue)
            {
                break;
            }

            /* The Ministry / Governorate / Municipality chain is three levels deep, so this walk is
             * bounded in practice; the guard keeps a corrupted parent chain from looping forever. */
            if (++depth > 100)
            {
                throw new UserFriendlyException(
                    "The organization hierarchy is deeper than the supported chain.",
                    MunicipalityDomainErrorCodes.OrganizationParentCycle);
            }

            current = await FindParentAsync(current.ParentOrganizationId, cancellationToken);
        }
    }

    private async Task EnsureChangeableTypeAsync(Organization organization, CancellationToken cancellationToken)
    {
        var children = await _organizationRepository
            .GetChildrenAsync(organization.Id, cancellationToken: cancellationToken);

        if (children.Count > 0)
        {
            throw new UserFriendlyException(
                "An organization with child organizations cannot change type.",
                MunicipalityDomainErrorCodes.OrganizationTypeChangeBlocked);
        }

        if (await _teamRepository.HasActiveTeamAsync(organization.Id, cancellationToken))
        {
            throw new UserFriendlyException(
                "An organization with teams cannot change type.",
                MunicipalityDomainErrorCodes.OrganizationTypeChangeBlocked);
        }
    }
}
