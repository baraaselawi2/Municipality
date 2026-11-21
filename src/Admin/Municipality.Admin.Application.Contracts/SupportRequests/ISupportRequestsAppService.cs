using System;
using System.Threading.Tasks;
using Municipality.SupportRequests;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.SupportRequests;

public interface ISupportRequestsAppService : IApplicationService
{
    Task<PagedResultDto<SupportRequestDto>> GetListAsync(GetSupportRequestsInput input);

    Task<SupportRequestDto> GetAsync(Guid id);

    Task<SupportRequestDto> CreateAsync(CreateSupportRequestDto input);

    Task<SupportRequestDto> AcceptAsync(Guid id);

    Task<SupportRequestDto> RejectAsync(Guid id, RespondSupportRequestDto input);

    Task<SupportRequestDto> FulfillAsync(Guid id, RespondSupportRequestDto input);
}
