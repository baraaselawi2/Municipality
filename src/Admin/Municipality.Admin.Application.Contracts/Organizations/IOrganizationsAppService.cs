using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.Organizations;

public interface IOrganizationsAppService : IApplicationService
{
    Task<OrganizationDto> GetAsync(Guid id);

    Task<PagedResultDto<OrganizationDto>> GetListAsync(GetOrganizationsInput input);

    Task<OrganizationDto> CreateAsync(CreateOrganizationDto input);

    Task<OrganizationDto> UpdateAsync(Guid id, UpdateOrganizationDto input);

    Task<OrganizationDto> SetIsActiveAsync(Guid id, SetOrganizationIsActiveDto input);

    Task<UserOrganizationAssignmentDto> AssignUserToOrganizationAsync(AssignUserToOrganizationDto input);

    Task RemoveUserFromOrganizationAsync(RemoveUserFromOrganizationDto input);

    Task<PagedResultDto<AssignedUserDto>> GetAssignedUsersAsync(GetAssignedUsersInput input);

    /// <summary>
    /// Replaces a municipality's boundary (WKT, longitude latitude order). A null WKT clears it.
    /// </summary>
    Task<OrganizationDto> SetBoundaryAsync(Guid id, SetOrganizationBoundaryDto input);
}
