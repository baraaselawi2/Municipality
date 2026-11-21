using System.Threading.Tasks;
using Municipality.Events;
using Municipality.Issues;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Municipality.Notifications;

/// <summary>
/// Notifications for the triage half of the issue workflow. These handlers are the only subscribers
/// to the workflow events; they never see HTTP, and the application layers do not reference them.
/// </summary>
public class IssueNotificationHandler :
    ILocalEventHandler<IssueCreatedEvent>,
    ILocalEventHandler<IssueStatusChangedEvent>,
    ILocalEventHandler<IssueAssignedToTeamEvent>,
    ILocalEventHandler<IssuePriorityChangedEvent>,
    ITransientDependency
{
    private readonly NotificationRecipientResolver _recipients;
    private readonly NotificationWriter _writer;

    public IssueNotificationHandler(
        NotificationRecipientResolver recipients,
        NotificationWriter writer)
    {
        _recipients = recipients;
        _writer = writer;
    }

    public async Task HandleEventAsync(IssueCreatedEvent eventData)
    {
        await _writer.NotifyManyAsync(
            await _recipients.ForOrganizationAsync(eventData.MunicipalityId),
            NotificationKind.IssueCreated,
            $"New issue {eventData.TrackingNumber} was reported in your municipality.",
            new NotificationReferences(eventData.IssueId));
    }

    public async Task HandleEventAsync(IssueStatusChangedEvent eventData)
    {
        /* The citizen learns their report started moving at the first transition only; the
         * completion notice rides on ResolutionApprovedEvent. */
        if (eventData.ToStatus != IssueStatus.InProgress ||
            eventData.FromStatus != IssueStatus.Pending)
        {
            return;
        }

        await _writer.NotifyAsync(
            eventData.CitizenId,
            NotificationKind.IssueStarted,
            $"Your issue {eventData.TrackingNumber} is now being worked on.",
            new NotificationReferences(eventData.IssueId));
    }

    public async Task HandleEventAsync(IssueAssignedToTeamEvent eventData)
    {
        await _writer.NotifyManyAsync(
            await _recipients.ForTeamAsync(eventData.TeamId),
            NotificationKind.IssueAssignedToTeam,
            $"Issue {eventData.TrackingNumber} was assigned to your team.",
            new NotificationReferences(eventData.IssueId, TeamId: eventData.TeamId));
    }

    public async Task HandleEventAsync(IssuePriorityChangedEvent eventData)
    {
        if (eventData.TeamId == null)
        {
            return;
        }

        await _writer.NotifyManyAsync(
            await _recipients.ForTeamAsync(eventData.TeamId.Value),
            NotificationKind.IssuePriorityChanged,
            $"The priority of issue {eventData.TrackingNumber} is now {eventData.NewPriority}.",
            new NotificationReferences(eventData.IssueId, TeamId: eventData.TeamId));
    }
}
