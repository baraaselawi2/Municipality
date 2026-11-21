using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Municipality.Citizen.Issues;
using Volo.Abp.Content;

namespace Municipality.Controllers;

[Route("api/citizen/citizen-issues")]
public class CitizenIssueUploadsController : MunicipalityController
{
    private readonly ICitizenIssuesAppService _issuesAppService;

    public CitizenIssueUploadsController(ICitizenIssuesAppService issuesAppService)
    {
        _issuesAppService = issuesAppService;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public Task<CitizenIssueDto> CreateAsync([FromForm] CreateIssueWithFilesForm form)
    {
        /* The DTO the application service validates, built from form parts instead of a body. */
        return _issuesAppService.CreateAsync(new CreateIssueDto
        {
            CategoryId = form.CategoryId,
            SubCategoryId = form.SubCategoryId,
            Latitude = form.Latitude,
            Longitude = form.Longitude,
            Address = form.Address,
            Description = form.Description,
            Images = form.Images.Select(x => new FormFileRemoteStreamContent(x)).Cast<IRemoteStreamContent>().ToList()
        });
    }
}
