using System;
using System.Threading.Tasks;

namespace Municipality.Notifications;

/// <summary>
/// The workflow rows a notification points at. Passing them as one value keeps the writer's
/// signature free of three interchangeable optional identifiers.
/// </summary>
public record NotificationReferences(
    Guid? IssueId = null,
    Guid? SupportRequestId = null,
    Guid? TeamId = null);
