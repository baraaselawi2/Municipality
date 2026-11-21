using Municipality.Notifications;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Notifications;

public class GetNotificationsInput : PagedAndSortedResultRequestDto
{
    public bool UnreadOnly { get; set; }
}
