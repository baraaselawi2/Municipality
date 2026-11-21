using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Citizen.Permissions;
using Municipality.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Timing;

namespace Municipality.Citizen.Notifications;

public class CitizenNotificationsAppService : MunicipalityCitizenAppService, ICitizenNotificationsAppService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IClock _clock;

    public CitizenNotificationsAppService(
        INotificationRepository notificationRepository,
        IClock clock)
    {
        _notificationRepository = notificationRepository;
        _clock = clock;
    }

    [Authorize(MunicipalityCitizenPermissions.Notifications.View)]
    public async Task<PagedResultDto<CitizenNotificationDto>> GetListAsync(
        GetCitizenNotificationsInput input)
    {
        var userId = CurrentUser.Id!.Value;

        var unreadOnly = input.UnreadOnly ? true : (bool?)null;

        var totalCount = await _notificationRepository.GetCountAsync(userId, unreadOnly);
        var notifications = await _notificationRepository.GetPagedListAsync(
            userId,
            unreadOnly,
            input.SkipCount,
            input.MaxResultCount);

        return new PagedResultDto<CitizenNotificationDto>(
            totalCount,
            notifications.Select(Map).ToList());
    }

    [Authorize(MunicipalityCitizenPermissions.Notifications.View)]
    public async Task<CitizenUnreadCountDto> GetUnreadCountAsync()
    {
        return new CitizenUnreadCountDto
        {
            Count = await _notificationRepository.GetCountAsync(CurrentUser.Id!.Value, true)
        };
    }

    [Authorize(MunicipalityCitizenPermissions.Notifications.MarkAsRead)]
    public async Task MarkAsReadAsync(Guid id)
    {
        var notification = await _notificationRepository.FindAsync(id);

        if (notification == null || notification.UserId != CurrentUser.Id!.Value)
        {
            throw MunicipalityExceptions.NotFound();
        }

        notification.MarkRead(_clock.Now);

        await _notificationRepository.UpdateAsync(notification, autoSave: true);
    }

    [Authorize(MunicipalityCitizenPermissions.Notifications.MarkAsRead)]
    public async Task<int> MarkAllAsReadAsync()
    {
        return await _notificationRepository.MarkAllReadAsync(CurrentUser.Id!.Value, _clock.Now);
    }

    private static CitizenNotificationDto Map(InAppNotification notification)
    {
        return new CitizenNotificationDto
        {
            Id = notification.Id,
            Kind = notification.Kind,
            Message = notification.Message,
            IssueId = notification.IssueId,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreationTime = notification.CreationTime
        };
    }
}
