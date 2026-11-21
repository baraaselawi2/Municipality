using Municipality.Issues;
using Volo.Abp.Application.Dtos;

namespace Municipality.Citizen.Issues;

public class GetMyIssuesInput : PagedAndSortedResultRequestDto
{
    public IssueStatus? Status { get; set; }
}
