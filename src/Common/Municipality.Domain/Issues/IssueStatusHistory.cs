using System;
using Volo.Abp.Domain.Entities;

namespace Municipality.Issues;

public class IssueStatusHistory : Entity<Guid>
{
    public IssueStatus? FromStatus { get; private set; }

    public IssueStatus ToStatus { get; private set; }

    public DateTime ChangedAt { get; private set; }

    public Guid? ChangedBy { get; private set; }

    public string? Reason { get; private set; }

    protected IssueStatusHistory()
    {
    }

    public IssueStatusHistory(
        Guid id,
        IssueStatus? fromStatus,
        IssueStatus toStatus,
        Guid? changedBy,
        DateTime changedAt,
        string? reason = null)
        : base(id)
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
        Reason = reason;
    }
}
