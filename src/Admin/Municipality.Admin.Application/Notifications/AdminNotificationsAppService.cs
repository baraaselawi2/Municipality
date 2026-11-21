using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Timing;

namespace Municipality.Admin.Notifications;

/// <summary>
/// Notifications are addressed to a user id, so no organization scope applies: the caller only ever
/// reads and marks their own rows. Marking needs no extra permission because it cannot affect
/// anybody else's inbox.
/// </summary>
public class AdminNotificationsAppService : MunicipalityAdminAppService, IAdminNotificationsAppService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IClock _clock;

    public AdminNotificationsAppService(
        INotificationRepository notificationRepository,
        IClock clock)
    {
        _notificationRepository = notificationRepository;
        _clock = clock;
    }

    [Authorize(MunicipalityAdminPermissions.Notifications.View)]
    public async Task<PagedResultDto<NotificationDto>> GetListAsync(GetNotificationsInput input)
    {
        var userId = CurrentUser.Id!.Value;

        var totalCount = await _notificationRepository.GetCountAsync(
            userId,
            input.UnreadOnly ? true : null);

        var notifications = await _notificationRepository.GetPagedListAsync(
            userId,
            input.UnreadOnly ? true : null,
            input.SkipCount,
            input.MaxResultCount);

        return new PagedResultDto<NotificationDto>(
            totalCount,
            notifications.Select(Map).ToList());
    }

    [Authorize(MunicipalityAdminPermissions.Notifications.View)]
    public async Task<UnreadCountDto> GetUnreadCountAsync()
    {
        return new UnreadCountDto
        {
            Count = await _notificationRepository.GetCountAsync(CurrentUser.Id!.Value, true)
        };
    }

    [Authorize(MunicipalityAdminPermissions.Notifications.View)]
    public async Task MarkAsReadAsync(Guid id)
    {
        var userId = CurrentUser.Id!.Value;

        var notification = await _notificationRepository.FindAsync(id);

        /* Another user's notification reads as missing, not as forbidden. */
        if (notification == null || notification.UserId != userId)
        {
            throw MunicipalityExceptions.NotFound();
        }

        notification.MarkRead(_clock.Now);

        await _notificationRepository.UpdateAsync(notification, autoSave: true);
    }

    [Authorize(MunicipalityAdminPermissions.Notifications.View)]
    public async Task<int> MarkAllAsReadAsync()
    {
        return await _notificationRepository.MarkAllReadAsync(CurrentUser.Id!.Value, _clock.Now);
    }

    private static NotificationDto Map(InAppNotification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            Kind = notification.Kind,
            Message = notification.Message,
            IssueId = notification.IssueId,
            SupportRequestId = notification.SupportRequestId,
            TeamId = notification.TeamId,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreationTime = notification.CreationTime
        };
    }
}
