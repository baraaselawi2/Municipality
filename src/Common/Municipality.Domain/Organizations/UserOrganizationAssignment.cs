using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Municipality.Organizations;

public class UserOrganizationAssignment : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }

    public Guid OrganizationId { get; private set; }

    public DateTime AssignedAt { get; private set; }

    public DateTime? EndedAt { get; private set; }

    public bool IsCurrent => EndedAt == null;

    protected UserOrganizationAssignment()
    {
    }

    public UserOrganizationAssignment(
        Guid id,
        Guid userId,
        Guid organizationId,
        DateTime assignedAt)
        : base(id)
    {
        UserId = userId;
        OrganizationId = organizationId;
        AssignedAt = assignedAt;
    }

    public void End(DateTime endedAt)
    {
        if (!IsCurrent)
        {
            throw new UserFriendlyException(
                "This assignment has already ended.",
                MunicipalityDomainErrorCodes.AssignmentAlreadyEnded);
        }

        EndedAt = endedAt;
    }
}
