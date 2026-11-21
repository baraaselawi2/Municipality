using System;
using Municipality.Notifications;

namespace Municipality.Citizen.Notifications;

public class CitizenNotificationDto
{
    public Guid Id { get; set; }

    public NotificationKind Kind { get; set; }

    public string Message { get; set; } = string.Empty;

    public Guid? IssueId { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }

    public DateTime CreationTime { get; set; }
}
