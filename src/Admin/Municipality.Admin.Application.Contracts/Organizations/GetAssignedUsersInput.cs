using System;
using Municipality.Organizations;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Organizations;

public class GetAssignedUsersInput : PagedResultRequestDto
{
    public Guid OrganizationId { get; set; }
}
