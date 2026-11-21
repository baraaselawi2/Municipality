namespace Municipality.Notifications;

/// <summary>
/// The in-app notification kinds. Every workflow event that informs a person maps to one value;
/// notifications are stored rows, never an external channel.
/// </summary>
public enum NotificationKind
{
    IssueCreated = 1,
    IssueStarted = 2,
    IssueAssignedToTeam = 3,
    IssuePriorityChanged = 4,
    WorkReadyForReview = 5,
    ResolutionSubmitted = 6,
    ResolutionRejected = 7,
    IssueCompleted = 8,
    SupportRequestCreated = 9,
    SupportRequestAccepted = 10,
    SupportRequestRejected = 11,
    SupportRequestFulfilled = 12,
}
