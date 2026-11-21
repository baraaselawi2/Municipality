using System;
using System.Threading.Tasks;
using Municipality.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.Notifications;

public interface IAdminNotificationsAppService : IApplicationService
{
    Task<PagedResultDto<NotificationDto>> GetListAsync(GetNotificationsInput input);

    Task<UnreadCountDto> GetUnreadCountAsync();

    Task MarkAsReadAsync(Guid id);

    Task<int> MarkAllAsReadAsync();
}
