using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.Teams;

public interface ITeamsAppService : IApplicationService
{
    Task<TeamDto> GetAsync(Guid id);

    Task<TeamMembersDto> GetMembersAsync(Guid id, GetTeamMembersInput input);

    Task<PagedResultDto<TeamDto>> GetListAsync(GetTeamsInput input);

    Task<TeamDto> CreateAsync(CreateTeamDto input);

    Task<TeamDto> UpdateAsync(Guid id, UpdateTeamDto input);

    Task<TeamDto> SetIsActiveAsync(Guid id, SetTeamIsActiveDto input);

    Task<TeamMemberDto> AssignSupervisorToTeamAsync(AssignSupervisorToTeamDto input);

    Task RemoveSupervisorFromTeamAsync(RemoveSupervisorFromTeamDto input);

    Task<TeamMemberDto> AddEmployeeToTeamAsync(AddEmployeeToTeamDto input);

    Task RemoveEmployeeFromTeamAsync(RemoveEmployeeFromTeamDto input);

    Task<TeamMemberDto> TransferEmployeeAsync(TransferEmployeeDto input);
}
