using System;
using Volo.Abp.Domain.Entities;

namespace Municipality.Issues;

public class IssuePriorityHistory : Entity<Guid>
{
    public IssuePriority? FromPriority { get; private set; }

    public IssuePriority ToPriority { get; private set; }

    public DateTime ChangedAt { get; private set; }

    public Guid ChangedBy { get; private set; }

    protected IssuePriorityHistory()
    {
    }

    public IssuePriorityHistory(
        Guid id,
        IssuePriority? fromPriority,
        IssuePriority toPriority,
        Guid changedBy,
        DateTime changedAt)
        : base(id)
    {
        FromPriority = fromPriority;
        ToPriority = toPriority;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
    }
}
