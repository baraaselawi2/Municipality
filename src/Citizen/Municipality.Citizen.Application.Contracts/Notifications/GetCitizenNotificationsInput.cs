using Municipality.Notifications;
using Volo.Abp.Application.Dtos;

namespace Municipality.Citizen.Notifications;

public class GetCitizenNotificationsInput : PagedAndSortedResultRequestDto
{
    public bool UnreadOnly { get; set; }
}
