using System.Threading.Tasks;
using Municipality.Events;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Municipality.Notifications;

/// <summary>
/// Notifications for the resolution half of the issue workflow: the supervisor who submitted, the
/// branch that verifies, and the citizen whose report closes.
/// </summary>
public class ResolutionNotificationHandler :
    ILocalEventHandler<WorkReadyForReviewEvent>,
    ILocalEventHandler<ResolutionSubmittedEvent>,
    ILocalEventHandler<ResolutionRejectedEvent>,
    ILocalEventHandler<ResolutionApprovedEvent>,
    ITransientDependency
{
    private readonly NotificationRecipientResolver _recipients;
    private readonly NotificationWriter _writer;

    public ResolutionNotificationHandler(
        NotificationRecipientResolver recipients,
        NotificationWriter writer)
    {
        _recipients = recipients;
        _writer = writer;
    }

    public async Task HandleEventAsync(WorkReadyForReviewEvent eventData)
    {
        var supervisorId = await _recipients.SupervisorOfTeamAsync(eventData.TeamId);

        if (supervisorId != null)
        {
            await _writer.NotifyAsync(
                supervisorId.Value,
                NotificationKind.WorkReadyForReview,
                $"Work on issue {eventData.TrackingNumber} is ready for your review.",
                new NotificationReferences(eventData.IssueId, TeamId: eventData.TeamId));
        }
    }

    public async Task HandleEventAsync(ResolutionSubmittedEvent eventData)
    {
        await _writer.NotifyManyAsync(
            await _recipients.ForOrganizationAsync(eventData.MunicipalityId),
            NotificationKind.ResolutionSubmitted,
            $"A resolution for issue {eventData.TrackingNumber} awaits verification.",
            new NotificationReferences(eventData.IssueId));
    }

    public async Task HandleEventAsync(ResolutionRejectedEvent eventData)
    {
        await _writer.NotifyAsync(
            eventData.SupervisorId,
            NotificationKind.ResolutionRejected,
            $"The resolution for issue {eventData.TrackingNumber} was rejected: {eventData.Reason}",
            new NotificationReferences(eventData.IssueId, TeamId: eventData.TeamId));
    }

    public async Task HandleEventAsync(ResolutionApprovedEvent eventData)
    {
        await _writer.NotifyAsync(
            eventData.CitizenId,
            NotificationKind.IssueCompleted,
            $"Your issue {eventData.TrackingNumber} has been completed.",
            new NotificationReferences(eventData.IssueId));

        if (eventData.TeamId != null)
        {
            await _writer.NotifyAsync(
                eventData.SupervisorId,
                NotificationKind.IssueCompleted,
                $"The resolution for issue {eventData.TrackingNumber} was approved.",
                new NotificationReferences(eventData.IssueId, TeamId: eventData.TeamId));
        }
    }
}
