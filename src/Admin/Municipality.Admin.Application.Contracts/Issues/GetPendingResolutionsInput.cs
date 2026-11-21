using System;
using Municipality.Issues;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.Issues;

public class GetPendingResolutionsInput : PagedAndSortedResultRequestDto
{
    public Guid? MunicipalityId { get; set; }
}
