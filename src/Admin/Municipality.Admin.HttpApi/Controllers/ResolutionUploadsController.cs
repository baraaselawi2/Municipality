using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Municipality.Admin.Issues;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Content;

namespace Municipality.Admin.Controllers;

[Route("api/admin/issues")]
public class ResolutionUploadsController : AbpControllerBase
{
    private readonly IIssuesAppService _issuesAppService;

    public ResolutionUploadsController(IIssuesAppService issuesAppService)
    {
        _issuesAppService = issuesAppService;
    }

    [HttpPost("submit-resolution")]
    [Consumes("multipart/form-data")]
    public Task<IssueDto> SubmitResolutionAsync([FromForm] SubmitResolutionWithFilesForm form)
    {
        return _issuesAppService.SubmitResolutionAsync(new SubmitResolutionDto
        {
            IssueId = form.IssueId,
            Description = form.Description,
            Files = form.Files
                .Select(x => new FormFileRemoteStreamContent(x))
                .Cast<IRemoteStreamContent>()
                .ToList()
        });
    }
}
