using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Notifications;

/// <summary>
/// One in-app notification for one user. There is no external channel; a notification is simply a
/// row the recipient's list reads and marks as read.
/// </summary>
public class InAppNotification : CreationAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }

    public NotificationKind Kind { get; private set; }

    public string Message { get; private set; }

    public Guid? IssueId { get; private set; }

    public Guid? SupportRequestId { get; private set; }

    public Guid? TeamId { get; private set; }

    public bool IsRead { get; private set; }

    public DateTime? ReadAt { get; private set; }

    protected InAppNotification()
    {
        Message = string.Empty;
    }

    public InAppNotification(
        Guid id,
        Guid userId,
        NotificationKind kind,
        string message,
        Guid? issueId = null,
        Guid? supportRequestId = null,
        Guid? teamId = null)
        : base(id)
    {
        UserId = userId;
        Kind = kind;
        Message = Check.NotNullOrWhiteSpace(
            message,
            nameof(message),
            NotificationConsts.MessageMaxLength);
        IssueId = issueId;
        SupportRequestId = supportRequestId;
        TeamId = teamId;
    }

    public void MarkRead(DateTime now)
    {
        if (IsRead)
        {
            return;
        }

        IsRead = true;
        ReadAt = now;
    }
}
