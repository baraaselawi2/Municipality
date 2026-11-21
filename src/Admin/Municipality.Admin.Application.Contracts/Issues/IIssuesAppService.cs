using System;
using System.Threading.Tasks;
using Municipality.Issues;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.Issues;

public interface IIssuesAppService : IApplicationService
{
    Task<PagedResultDto<IssueDto>> GetListAsync(GetIssuesInput input);

    Task<IssueDetailsDto> GetAsync(Guid id);

    Task<PagedResultDto<IssueDto>> GetPendingResolutionsAsync(GetPendingResolutionsInput input);

    Task<IssueDto> SetPriorityAsync(Guid id, SetIssuePriorityDto input);

    Task<IssueDto> AssignTeamAsync(AssignIssueTeamDto input);

    Task<IssueDto> ReassignTeamAsync(ReassignIssueTeamDto input);

    Task<IssueDto> SubmitResolutionAsync(SubmitResolutionDto input);

    Task<IssueDto> ApproveResolutionAsync(ApproveResolutionDto input);

    Task<IssueDto> RejectResolutionAsync(RejectResolutionDto input);

    Task MarkWorkReadyAsync(MarkWorkReadyDto input);

    Task<FileContentDto> GetImageAsync(Guid issueId, Guid imageId);

    Task<FileContentDto> GetResolutionAttachmentAsync(Guid issueId, Guid attemptId, Guid attachmentId);
}
