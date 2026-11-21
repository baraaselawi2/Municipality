using System;
using Municipality.Notifications;

namespace Municipality.Admin.Notifications;

public class NotificationDto
{
    public Guid Id { get; set; }

    public NotificationKind Kind { get; set; }

    public string Message { get; set; } = string.Empty;

    public Guid? IssueId { get; set; }

    public Guid? SupportRequestId { get; set; }

    public Guid? TeamId { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }

    public DateTime CreationTime { get; set; }
}
