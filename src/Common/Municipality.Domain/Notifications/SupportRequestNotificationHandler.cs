using System.Threading.Tasks;
using Municipality.Events;
using Municipality.SupportRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Municipality.Notifications;

/// <summary>
/// Notifications for the support ladder: the organization asked for help, then the one that asked.
/// </summary>
public class SupportRequestNotificationHandler :
    ILocalEventHandler<SupportRequestCreatedEvent>,
    ILocalEventHandler<SupportRequestRespondedEvent>,
    ITransientDependency
{
    private readonly NotificationRecipientResolver _recipients;
    private readonly NotificationWriter _writer;

    public SupportRequestNotificationHandler(
        NotificationRecipientResolver recipients,
        NotificationWriter writer)
    {
        _recipients = recipients;
        _writer = writer;
    }

    public async Task HandleEventAsync(SupportRequestCreatedEvent eventData)
    {
        await _writer.NotifyManyAsync(
            await _recipients.ForOrganizationAsync(eventData.ToOrganizationId),
            NotificationKind.SupportRequestCreated,
            $"A support request for issue {eventData.IssueTrackingNumber} was sent to your organization.",
            new NotificationReferences(eventData.IssueId, eventData.SupportRequestId));
    }

    public async Task HandleEventAsync(SupportRequestRespondedEvent eventData)
    {
        await _writer.NotifyManyAsync(
            await _recipients.ForOrganizationAsync(eventData.FromOrganizationId),
            eventData.NewStatus switch
            {
                SupportRequestStatus.Accepted => NotificationKind.SupportRequestAccepted,
                SupportRequestStatus.Rejected => NotificationKind.SupportRequestRejected,
                _ => NotificationKind.SupportRequestFulfilled
            },
            $"The support request for issue {eventData.IssueTrackingNumber} was " +
            $"{eventData.NewStatus.ToString().ToLowerInvariant()}.",
            new NotificationReferences(eventData.IssueId, eventData.SupportRequestId));
    }
}
