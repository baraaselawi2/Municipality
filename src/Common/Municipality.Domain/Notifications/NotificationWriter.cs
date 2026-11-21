using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace Municipality.Notifications;

/// <summary>
/// The only writer of in-app notification rows. Rows are inserted without an autosave, so they
/// commit inside the unit of work of the transition that raised the event: a notification cannot
/// exist for a change that was rolled back.
/// </summary>
public class NotificationWriter : ITransientDependency
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IGuidGenerator _guidGenerator;

    public NotificationWriter(
        INotificationRepository notificationRepository,
        IGuidGenerator guidGenerator)
    {
        _notificationRepository = notificationRepository;
        _guidGenerator = guidGenerator;
    }

    public async Task NotifyManyAsync(
        IReadOnlyList<Guid> userIds,
        NotificationKind kind,
        string message,
        NotificationReferences references)
    {
        foreach (var userId in userIds)
        {
            await NotifyAsync(userId, kind, message, references);
        }
    }

    public async Task NotifyAsync(
        Guid userId,
        NotificationKind kind,
        string message,
        NotificationReferences references)
    {
        if (userId == Guid.Empty)
        {
            return;
        }

        await _notificationRepository.InsertAsync(
            new InAppNotification(
                _guidGenerator.Create(),
                userId,
                kind,
                Trim(message),
                references.IssueId,
                references.SupportRequestId,
                references.TeamId),
            autoSave: false);
    }

    private static string Trim(string message)
    {
        return message.Length <= NotificationConsts.MessageMaxLength
            ? message
            : message[..(NotificationConsts.MessageMaxLength - 1)] + "…";
    }
}
