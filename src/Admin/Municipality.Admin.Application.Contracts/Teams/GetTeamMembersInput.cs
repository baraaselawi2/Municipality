using Municipality.Teams;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Teams;

/// <summary>
/// Pages the current employees; the supervisor is at most one row and is always returned.
/// </summary>
public class GetTeamMembersInput : PagedResultRequestDto
{
}
