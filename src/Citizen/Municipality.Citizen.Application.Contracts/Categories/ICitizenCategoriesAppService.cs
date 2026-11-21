using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Municipality.Citizen.Categories;

/// <summary>
/// Citizens read the classification tree only to file a report, so the list holds active entries
/// exclusively and there is no single-item endpoint to probe for hidden ids.
/// </summary>
public interface ICitizenCategoriesAppService : IApplicationService
{
    Task<List<CitizenCategoryDto>> GetListAsync();
}
