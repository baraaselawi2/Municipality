using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Municipality.Teams;

public class SupervisorTeamAssignment : AggregateRoot<Guid>
{
    public Guid SupervisorId { get; private set; }

    public Guid TeamId { get; private set; }

    public DateTime AssignedAt { get; private set; }

    public DateTime? EndedAt { get; private set; }

    public Guid AssignedBy { get; private set; }

    public bool IsCurrent => EndedAt == null;

    protected SupervisorTeamAssignment()
    {
    }

    public SupervisorTeamAssignment(
        Guid id,
        Guid supervisorId,
        Guid teamId,
        Guid assignedBy,
        DateTime assignedAt)
        : base(id)
    {
        SupervisorId = supervisorId;
        TeamId = teamId;
        AssignedBy = assignedBy;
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
