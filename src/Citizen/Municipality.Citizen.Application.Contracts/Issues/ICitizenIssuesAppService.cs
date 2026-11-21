using System;
using System.Threading.Tasks;
using Municipality.Issues;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Citizen.Issues;

public interface ICitizenIssuesAppService : IApplicationService
{
    Task<PagedResultDto<CitizenIssueDto>> GetListAsync(GetMyIssuesInput input);

    Task<CitizenIssueDetailsDto> GetAsync(Guid id);

    Task<CitizenIssueDto> CreateAsync(CreateIssueDto input);

    Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId);
}
