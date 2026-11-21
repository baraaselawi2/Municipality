using System;
using System.Threading.Tasks;
using Municipality.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Citizen.Notifications;

public interface ICitizenNotificationsAppService : IApplicationService
{
    Task<PagedResultDto<CitizenNotificationDto>> GetListAsync(GetCitizenNotificationsInput input);

    Task<CitizenUnreadCountDto> GetUnreadCountAsync();

    Task MarkAsReadAsync(Guid id);

    Task<int> MarkAllAsReadAsync();
}
