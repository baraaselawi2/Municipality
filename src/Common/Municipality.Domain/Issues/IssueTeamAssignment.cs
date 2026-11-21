using System;
using Volo.Abp.Domain.Entities;

namespace Municipality.Issues;

public class IssueTeamAssignment : Entity<Guid>
{
    public Guid TeamId { get; private set; }

    public DateTime AssignedAt { get; private set; }

    public DateTime? EndedAt { get; private set; }

    public Guid AssignedBy { get; private set; }

    public bool IsCurrent => EndedAt == null;

    protected IssueTeamAssignment()
    {
    }

    public IssueTeamAssignment(
        Guid id,
        Guid teamId,
        Guid assignedBy,
        DateTime assignedAt)
        : base(id)
    {
        TeamId = teamId;
        AssignedBy = assignedBy;
        AssignedAt = assignedAt;
    }

    public void End(DateTime endedAt)
    {
        EndedAt ??= endedAt;
    }
}
